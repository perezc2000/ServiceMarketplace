using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.Parties.Domain;
using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

namespace ServiceMarketplace.Parties.Application.UseCases;

public sealed record GetCurrentProviderOnboardingQuery();
public sealed record SubmitProviderDocumentCommand(string UserId, UploadProviderDocumentRequest Document);
public sealed record SubmitProviderForReviewCommand(string UserId, SubmitProviderOnboardingRequest Request);
public sealed record GetProviderReviewSubmissionQuery(string ProviderProfileId);
public sealed record ReviewProviderVerificationCommand(string ProviderProfileId, string ReviewerUserId, ReviewProviderVerificationRequest Request);
public sealed record GetProviderPublicProfileQuery(string PublicSlug);

public sealed class GetCurrentProviderOnboardingHandler(
    ICurrentUserAccessor currentUserAccessor,
    IUserRepository userRepository,
    IProviderProfileRepository providerProfileRepository,
    IUploadedDocumentRepository uploadedDocumentRepository)
{
    public async Task<Result<ProviderOnboardingResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var currentUser = currentUserAccessor.GetCurrentUser();
        if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return Result<ProviderOnboardingResponse>.Failure(new Error("parties.provider_onboarding.unauthenticated", "An authenticated provider user is required."));
        }

        var user = await userRepository.GetByIdAsync(currentUser.UserId, cancellationToken);
        var profile = await providerProfileRepository.GetByUserIdAsync(currentUser.UserId, cancellationToken);
        if (user is null || profile is null)
        {
            return Result<ProviderOnboardingResponse>.Failure(new Error("parties.provider_onboarding.profile_missing", "The provider onboarding record could not be found."));
        }

        var documents = await uploadedDocumentRepository.ListByOwnerAsync(profile.Id, cancellationToken);
        return Result<ProviderOnboardingResponse>.Success(ProviderOnboardingReadModelFactory.ToOnboardingResponse(user, profile, documents));
    }
}

public sealed class SubmitProviderDocumentHandler(
    IProviderProfileRepository providerProfileRepository,
    IUploadedDocumentRepository uploadedDocumentRepository,
    PartiesIdempotentCommandExecutor idempotentCommandExecutor,
    TimeProvider timeProvider)
{
    public Task<Result<ProviderDocumentResponse>> HandleAsync(SubmitProviderDocumentCommand command, CancellationToken cancellationToken)
        => idempotentCommandExecutor.ExecuteAsync(
            "parties.provider_document.upload",
            command.Document.IdempotencyKey,
            new { command.UserId, command.Document },
            async ct =>
            {
                var profile = await providerProfileRepository.GetByUserIdAsync(command.UserId, ct);
                if (profile is null)
                {
                    return Result<ProviderDocumentResponse>.Failure(new Error("parties.provider_document.profile_missing", "The provider profile could not be found."));
                }

                var utcNow = timeProvider.GetUtcNow().UtcDateTime;
                var documentResult = UploadedDocument.Create(
                    Guid.NewGuid().ToString("N"),
                    profile.Id,
                    nameof(ProviderProfile),
                    PartyProfileMapping.MapDocumentType(command.Document.DocumentType),
                    command.Document.FileName,
                    command.Document.ContentType,
                    command.Document.StorageKey,
                    command.Document.ContentLengthBytes,
                    utcNow);

                if (documentResult.IsFailure)
                {
                    return Result<ProviderDocumentResponse>.Failure(documentResult.Error!);
                }

                var attachResult = profile.AttachDocument(documentResult.Value!.Id, utcNow);
                if (attachResult.IsFailure)
                {
                    return Result<ProviderDocumentResponse>.Failure(attachResult.Error!);
                }

                await uploadedDocumentRepository.SaveAsync(documentResult.Value!, ct);
                await providerProfileRepository.SaveAsync(profile, ct);
                return Result<ProviderDocumentResponse>.Success(ProviderOnboardingReadModelFactory.ToDocumentResponse(documentResult.Value!));
            },
            cancellationToken);
}

public sealed class SubmitProviderForReviewHandler(
    IProviderProfileRepository providerProfileRepository,
    IUserRepository userRepository,
    IUploadedDocumentRepository uploadedDocumentRepository,
    PartiesIdempotentCommandExecutor idempotentCommandExecutor,
    TimeProvider timeProvider)
{
    public Task<Result<ProviderOnboardingResponse>> HandleAsync(SubmitProviderForReviewCommand command, CancellationToken cancellationToken)
        => idempotentCommandExecutor.ExecuteAsync(
            "parties.provider_onboarding.submit",
            command.Request.IdempotencyKey,
            new { command.UserId, command.Request },
            async ct =>
            {
                var user = await userRepository.GetByIdAsync(command.UserId, ct);
                var profile = await providerProfileRepository.GetByUserIdAsync(command.UserId, ct);
                if (user is null || profile is null)
                {
                    return Result<ProviderOnboardingResponse>.Failure(new Error("parties.provider_onboarding.profile_missing", "The provider onboarding record could not be found."));
                }

                var utcNow = timeProvider.GetUtcNow().UtcDateTime;
                var submitResult = profile.SubmitForReview(utcNow);
                if (submitResult.IsFailure)
                {
                    return Result<ProviderOnboardingResponse>.Failure(submitResult.Error!);
                }

                await providerProfileRepository.SaveAsync(profile, ct);
                var documents = await uploadedDocumentRepository.ListByOwnerAsync(profile.Id, ct);
                return Result<ProviderOnboardingResponse>.Success(ProviderOnboardingReadModelFactory.ToOnboardingResponse(user, profile, documents));
            },
            cancellationToken);
}

public sealed class ListPendingProviderReviewsHandler(
    IProviderProfileRepository providerProfileRepository,
    IUserRepository userRepository,
    IUploadedDocumentRepository uploadedDocumentRepository)
{
    public async Task<Result<IReadOnlyList<ProviderReviewQueueItemResponse>>> HandleAsync(CancellationToken cancellationToken)
    {
        var profiles = await providerProfileRepository.ListPendingReviewAsync(cancellationToken);
        var users = await userRepository.GetByIdsAsync(profiles.Select(profile => profile.UserId), cancellationToken);
        var usersById = users.ToDictionary(user => user.Id, StringComparer.OrdinalIgnoreCase);
        var responses = new List<ProviderReviewQueueItemResponse>(profiles.Count);

        foreach (var profile in profiles)
        {
            if (!usersById.TryGetValue(profile.UserId, out var user))
            {
                continue;
            }

            var documents = await uploadedDocumentRepository.ListByOwnerAsync(profile.Id, cancellationToken);
            responses.Add(ProviderOnboardingReadModelFactory.ToQueueItem(user, profile, documents));
        }

        return Result<IReadOnlyList<ProviderReviewQueueItemResponse>>.Success(responses.OrderBy(item => item.SubmittedUtc ?? item.UpdatedUtc).ToArray());
    }
}

public sealed class GetProviderReviewSubmissionHandler(
    IProviderProfileRepository providerProfileRepository,
    IUserRepository userRepository,
    IUploadedDocumentRepository uploadedDocumentRepository)
{
    public async Task<Result<ProviderReviewSubmissionResponse>> HandleAsync(GetProviderReviewSubmissionQuery query, CancellationToken cancellationToken)
    {
        var profile = await providerProfileRepository.GetByIdAsync(query.ProviderProfileId, cancellationToken);
        if (profile is null)
        {
            return Result<ProviderReviewSubmissionResponse>.Failure(new Error("parties.provider_review.profile_missing", "The provider profile could not be found."));
        }

        var user = await userRepository.GetByIdAsync(profile.UserId, cancellationToken);
        if (user is null)
        {
            return Result<ProviderReviewSubmissionResponse>.Failure(new Error("parties.provider_review.user_missing", "The provider user could not be found."));
        }

        var documents = await uploadedDocumentRepository.ListByOwnerAsync(profile.Id, cancellationToken);
        return Result<ProviderReviewSubmissionResponse>.Success(new ProviderReviewSubmissionResponse(
            ProviderOnboardingReadModelFactory.ToQueueItem(user, profile, documents),
            ProviderOnboardingReadModelFactory.ToOnboardingResponse(user, profile, documents)));
    }
}

public sealed class ReviewProviderVerificationHandler(
    IProviderProfileRepository providerProfileRepository,
    IUploadedDocumentRepository uploadedDocumentRepository,
    IUserRepository userRepository,
    PartiesIdempotentCommandExecutor idempotentCommandExecutor,
    TimeProvider timeProvider)
{
    public Task<Result<ProviderReviewSubmissionResponse>> HandleAsync(ReviewProviderVerificationCommand command, CancellationToken cancellationToken)
        => idempotentCommandExecutor.ExecuteAsync(
            "parties.provider_review.action",
            command.Request.IdempotencyKey,
            new { command.ProviderProfileId, command.ReviewerUserId, command.Request },
            async ct =>
            {
                var profile = await providerProfileRepository.GetByIdAsync(command.ProviderProfileId, ct);
                if (profile is null)
                {
                    return Result<ProviderReviewSubmissionResponse>.Failure(new Error("parties.provider_review.profile_missing", "The provider profile could not be found."));
                }

                var user = await userRepository.GetByIdAsync(profile.UserId, ct);
                if (user is null)
                {
                    return Result<ProviderReviewSubmissionResponse>.Failure(new Error("parties.provider_review.user_missing", "The provider user could not be found."));
                }

                var documents = (await uploadedDocumentRepository.ListByOwnerAsync(profile.Id, ct)).ToDictionary(document => document.Id, StringComparer.OrdinalIgnoreCase);
                var utcNow = timeProvider.GetUtcNow().UtcDateTime;
                var action = command.Request.Action.Trim().ToLowerInvariant();

                foreach (var approvedDocumentId in command.Request.ApprovedDocumentIds.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (documents.TryGetValue(approvedDocumentId, out var document))
                    {
                        var approveDocumentResult = document.MarkApproved(command.ReviewerUserId, command.Request.ReviewNotes, utcNow);
                        if (approveDocumentResult.IsFailure)
                        {
                            return Result<ProviderReviewSubmissionResponse>.Failure(approveDocumentResult.Error!);
                        }
                    }
                }

                foreach (var rejectedDocumentId in command.Request.RejectedDocumentIds.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (documents.TryGetValue(rejectedDocumentId, out var document))
                    {
                        var rejectDocumentResult = document.MarkRejected(command.ReviewerUserId, command.Request.ReviewNotes ?? "Document rejected during provider review.", utcNow);
                        if (rejectDocumentResult.IsFailure)
                        {
                            return Result<ProviderReviewSubmissionResponse>.Failure(rejectDocumentResult.Error!);
                        }
                    }
                }

                Result actionResult = action switch
                {
                    "start_review" => profile.StartReview(command.ReviewerUserId, command.Request.ReviewNotes, command.Request.InternalRiskNote, utcNow),
                    "approve" => ApproveProvider(profile, documents.Values, command, utcNow),
                    "reject" => profile.Reject(command.ReviewerUserId, command.Request.ReviewNotes ?? string.Empty, command.Request.InternalRiskNote, utcNow),
                    "suspend" => profile.Suspend(command.ReviewerUserId, command.Request.ReviewNotes ?? string.Empty, command.Request.InternalRiskNote, utcNow),
                    "add_note" => profile.AddInternalRiskNote(command.Request.InternalRiskNote ?? command.Request.ReviewNotes ?? string.Empty, utcNow),
                    _ => Result.Failure(new Error("parties.provider_review.action_invalid", "The requested provider review action is not supported."))
                };

                if (actionResult.IsFailure)
                {
                    return Result<ProviderReviewSubmissionResponse>.Failure(actionResult.Error!);
                }

                foreach (var document in documents.Values)
                {
                    await uploadedDocumentRepository.SaveAsync(document, ct);
                }

                await providerProfileRepository.SaveAsync(profile, ct);
                var updatedDocuments = await uploadedDocumentRepository.ListByOwnerAsync(profile.Id, ct);
                return Result<ProviderReviewSubmissionResponse>.Success(new ProviderReviewSubmissionResponse(
                    ProviderOnboardingReadModelFactory.ToQueueItem(user, profile, updatedDocuments),
                    ProviderOnboardingReadModelFactory.ToOnboardingResponse(user, profile, updatedDocuments)));
            },
            cancellationToken);

    private static Result ApproveProvider(ProviderProfile profile, IEnumerable<UploadedDocument> documents, ReviewProviderVerificationCommand command, DateTime utcNow)
    {
        foreach (var document in documents.Where(item => item.VerificationStatus == DocumentVerificationStatus.Pending))
        {
            var documentApproveResult = document.MarkApproved(command.ReviewerUserId, command.Request.ReviewNotes, utcNow);
            if (documentApproveResult.IsFailure)
            {
                return documentApproveResult;
            }
        }

        return profile.Approve(command.ReviewerUserId, command.Request.ReviewNotes, command.Request.InternalRiskNote, utcNow);
    }
}

public sealed class GetProviderPublicProfileHandler(IProviderProfileRepository providerProfileRepository, IUserRepository userRepository, IUploadedDocumentRepository uploadedDocumentRepository)
{
    public async Task<Result<ProviderPublicProfileResponse>> HandleAsync(GetProviderPublicProfileQuery query, CancellationToken cancellationToken)
    {
        var profile = await providerProfileRepository.GetByPublicSlugAsync(query.PublicSlug, cancellationToken);
        if (profile is null || !profile.IsPubliclyVisible)
        {
            return Result<ProviderPublicProfileResponse>.Failure(new Error("parties.provider_public_profile.missing", "The provider public profile could not be found."));
        }

        var user = await userRepository.GetByIdAsync(profile.UserId, cancellationToken);
        if (user is null)
        {
            return Result<ProviderPublicProfileResponse>.Failure(new Error("parties.provider_public_profile.user_missing", "The provider user could not be found."));
        }

        var documents = await uploadedDocumentRepository.ListByOwnerAsync(profile.Id, cancellationToken);
        return Result<ProviderPublicProfileResponse>.Success(ProviderOnboardingReadModelFactory.ToPublicProfile(profile, documents));
    }
}

internal static class ProviderOnboardingReadModelFactory
{
    public static ProviderOnboardingResponse ToOnboardingResponse(User user, ProviderProfile profile, IReadOnlyCollection<UploadedDocument> documents)
        => new(
            profile.Id,
            user.Id,
            user.DisplayName,
            profile.PublicSlug,
            profile.PublicDisplayName,
            profile.BusinessIdentity.LegalBusinessName,
            profile.BusinessIdentity.TaxResidenceCountryCode,
            profile.BusinessIdentity.BusinessType,
            profile.ServiceCategoryCodes.ToArray(),
            ToPricingBasis(profile.PricingBasis),
            profile.OnboardingStatus.ToString(),
            profile.Verification.Status.ToString(),
            profile.PayoutReadiness.ToString(),
            profile.IsPubliclyVisible,
            IsReadyForReview(profile),
            BuildTrustBadges(profile, documents).ToArray(),
            BuildCustomerVisibleTrustSummary(profile, documents),
            profile.Verification.InternalRiskNotes.ToArray(),
            profile.Verification.ReviewNotes,
            profile.Verification.SubmittedUtc,
            profile.Verification.ReviewStartedUtc,
            profile.Verification.ReviewedUtc,
            profile.CoverageZones.Select(ToCoverageZone).ToArray(),
            profile.PortfolioItems.Select(ToPortfolioItem).ToArray(),
            profile.AvailabilityProfile.WeeklyWindows.Select(ToAvailabilityWindow).ToArray(),
            profile.AvailabilityProfile.BlockedPeriods.Select(ToTimeRange).ToArray(),
            documents.Select(ToDocumentResponse).ToArray());

    public static ProviderReviewQueueItemResponse ToQueueItem(User user, ProviderProfile profile, IReadOnlyCollection<UploadedDocument> documents)
        => new(
            profile.Id,
            user.Id,
            user.Email,
            user.DisplayName,
            profile.PublicSlug,
            profile.PublicDisplayName,
            profile.OnboardingStatus.ToString(),
            profile.Verification.Status.ToString(),
            documents.Count,
            documents.Count(document => document.VerificationStatus == DocumentVerificationStatus.Pending),
            profile.UpdatedUtc,
            profile.Verification.SubmittedUtc);

    public static ProviderPublicProfileResponse ToPublicProfile(ProviderProfile profile, IReadOnlyCollection<UploadedDocument> documents)
        => new(
            profile.Id,
            profile.PublicSlug,
            profile.PublicDisplayName,
            profile.BusinessIdentity.LegalBusinessName,
            profile.ServiceCategoryCodes.ToArray(),
            ToPricingBasis(profile.PricingBasis),
            profile.CoverageZones.Select(ToCoverageZone).ToArray(),
            profile.PortfolioItems.Select(ToPortfolioItem).ToArray(),
            BuildTrustBadges(profile, documents).ToArray(),
            BuildCustomerVisibleTrustSummary(profile, documents),
            profile.Verification.Status == ProviderVerificationStatus.Approved);

    public static ProviderDocumentResponse ToDocumentResponse(UploadedDocument document)
        => new(document.Id, document.DocumentType.ToString(), document.FileName, document.ContentType, document.StorageKey, document.ContentLengthBytes, document.VerificationStatus.ToString(), document.ReviewNotes, document.UploadedUtc, document.ReviewedUtc);

    private static ProviderPricingBasisInput ToPricingBasis(ProviderPricingBasis pricingBasis)
        => new(pricingBasis.PricingModel, pricingBasis.StartingPrice?.Amount, pricingBasis.StartingPrice?.Currency, pricingBasis.UnitLabel);

    private static CoverageZoneInput ToCoverageZone(CoverageZone coverageZone)
        => new(coverageZone.ZoneCode, coverageZone.DisplayName, coverageZone.Center.Latitude, coverageZone.Center.Longitude, coverageZone.RadiusKilometers);

    private static PortfolioItemInput ToPortfolioItem(PortfolioItem item)
        => new(item.Id, item.Title, item.Summary);

    private static AvailabilityWindowInput ToAvailabilityWindow(RecurringAvailabilityWindow window)
        => new(window.DayOfWeek, window.StartsAtLocalTime, window.EndsAtLocalTime);

    private static TimeRangeInput ToTimeRange(UtcDateTimeRange range)
        => new(range.StartsAtUtc, range.EndsAtUtc);

    private static bool IsReadyForReview(ProviderProfile profile)
        => profile.OnboardingStatus is ProviderOnboardingStatus.InProgress or ProviderOnboardingStatus.ActionRequired or ProviderOnboardingStatus.Draft
           && profile.ServiceCategoryCodes.Count > 0
           && !profile.PricingBasis.IsUnspecified
           && profile.CoverageZones.Count > 0
           && profile.AvailabilityProfile.WeeklyWindows.Count > 0
           && profile.PortfolioItems.Count > 0
           && profile.Verification.DocumentIds.Count > 0;

    private static IReadOnlyCollection<string> BuildTrustBadges(ProviderProfile profile, IReadOnlyCollection<UploadedDocument> documents)
    {
        var badges = new List<string>();
        if (profile.Verification.Status == ProviderVerificationStatus.Approved)
        {
            badges.Add("verified-provider");
        }

        if (documents.Any(document => document.VerificationStatus == DocumentVerificationStatus.Approved))
        {
            badges.Add("documents-reviewed");
        }

        if (profile.PayoutReadiness == PayoutReadinessStatus.Ready)
        {
            badges.Add("payout-ready");
        }

        if (profile.CoverageZones.Count > 0)
        {
            badges.Add("coverage-confirmed");
        }

        return badges;
    }

    private static string BuildCustomerVisibleTrustSummary(ProviderProfile profile, IReadOnlyCollection<UploadedDocument> documents)
    {
        if (profile.Verification.Status == ProviderVerificationStatus.Approved)
        {
            var approvedDocuments = documents.Count(document => document.VerificationStatus == DocumentVerificationStatus.Approved);
            return approvedDocuments > 0
                ? $"Verified provider with {approvedDocuments} reviewed document{(approvedDocuments == 1 ? string.Empty : "s")}."
                : "Verified provider.";
        }

        return profile.OnboardingStatus switch
        {
            ProviderOnboardingStatus.UnderReview => "Provider verification is under review.",
            ProviderOnboardingStatus.Submitted => "Provider documents have been submitted for review.",
            ProviderOnboardingStatus.ActionRequired => "Provider must address verification feedback before becoming visible.",
            ProviderOnboardingStatus.Suspended => "Provider visibility is currently suspended.",
            _ => "Provider verification is in progress."
        };
    }
}