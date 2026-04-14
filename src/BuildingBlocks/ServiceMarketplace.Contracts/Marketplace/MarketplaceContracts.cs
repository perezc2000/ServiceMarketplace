using ServiceMarketplace.Contracts.Parties;

namespace ServiceMarketplace.Contracts.Marketplace;

public sealed record UpsertServiceCategoryRequest(
    string Name,
    string Slug,
    string? ParentCategoryId,
    string? Vertical,
    string[] Tags,
    int SortOrder);

public sealed record ServiceCategoryResponse(
    string Id,
    string Name,
    string Slug,
    string? ParentCategoryId,
    bool IsActive,
    string? Vertical,
    string[] Tags,
    int SortOrder,
    DateTime CreatedUtc,
    DateTime UpdatedUtc);

public sealed record UpsertServiceOfferingRequest(
    string CategoryId,
    string Title,
    string Description,
    string PricingModel,
    decimal? BasePrice,
    decimal? MinPrice,
    decimal? MaxPrice,
    string Currency,
    int? EstimatedDurationMinutes,
    string ZoneApplicabilityMode,
    string AvailabilityApplicabilityMode,
    bool InstantBookEligible,
    bool QuoteRequired,
    string[] SearchTags);

public sealed record ChangeServiceOfferingStatusRequest(string Status);

public sealed record ProviderOfferingSummaryResponse(
    string Id,
    string ProviderId,
    string CategoryId,
    string CategoryName,
    string CategorySlug,
    string Title,
    string Description,
    string PricingModel,
    decimal? BasePrice,
    decimal? MinPrice,
    decimal? MaxPrice,
    string Currency,
    int? EstimatedDurationMinutes,
    string ZoneApplicabilityMode,
    string AvailabilityApplicabilityMode,
    bool InstantBookEligible,
    bool QuoteRequired,
    string Status,
    string[] SearchTags,
    DateTime CreatedUtc,
    DateTime UpdatedUtc,
    DateTime? PublishedUtc);

public sealed record SearchServiceOfferingsRequest(
    string? Query,
    string? CategorySlug,
    string? CoverageZoneCode,
    decimal? MinimumPrice,
    decimal? MaximumPrice,
    int? AvailabilityDayOfWeek,
    decimal? MinimumRating,
    bool VerifiedOnly,
    bool InstantBookOnly,
    string? SortBy,
    int Skip,
    int Take);

public sealed record ServiceOfferingSearchItemResponse(
    string OfferingId,
    string ProviderId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string ProviderBusinessName,
    string CategoryId,
    string CategorySlug,
    string CategoryName,
    string Title,
    string Description,
    string PricingModel,
    decimal? BasePrice,
    decimal? MinPrice,
    decimal? MaxPrice,
    string Currency,
    int? EstimatedDurationMinutes,
    string[] CoverageZoneCodes,
    string[] CoverageZoneDisplayNames,
    string[] TrustBadges,
    bool IsVerified,
    bool InstantBookEligible,
    bool QuoteRequired,
    decimal? AverageRating,
    int TotalReviews,
    int? AverageResponseMinutes,
    int? ResponseRatePercent);

public sealed record SearchServiceOfferingsResponse(
    ServiceOfferingSearchItemResponse[] Items,
    int TotalCount,
    string? Query,
    string? CategorySlug,
    string? CoverageZoneCode,
    decimal? MinimumPrice,
    decimal? MaximumPrice,
    int? AvailabilityDayOfWeek,
    decimal? MinimumRating,
    bool VerifiedOnly,
    bool InstantBookOnly,
    string SortBy);

public sealed record MarketplaceProviderPublicProfileResponse(
    string ProviderId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string ProviderBusinessName,
    string CustomerVisibleTrustSummary,
    string[] TrustBadges,
    bool IsVerified,
    string[] CoverageZoneCodes,
    string[] CoverageZoneDisplayNames,
    ProviderOfferingSummaryResponse[] Offerings,
    decimal? AverageRating,
    int TotalReviews,
    int? AverageResponseMinutes,
    int? ResponseRatePercent,
    string[] ReviewHighlights);

public sealed record CreateQuoteRequestRequest(
    string CategoryId,
    string? OfferingId,
    string CoverageZoneCode,
    DateTime PreferredStartsAtUtc,
    DateTime PreferredEndsAtUtc,
    string Description,
    string Urgency,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string Currency,
    string[] AttachmentStorageKeys,
    string[] RequestedProviderIds,
    string? IdempotencyKey);

public sealed record QuoteRequestSummaryResponse(
    string Id,
    string CustomerId,
    string CategoryId,
    string CategoryName,
    string? OfferingId,
    string CoverageZoneCode,
    DateTime PreferredStartsAtUtc,
    DateTime PreferredEndsAtUtc,
    string Description,
    string Urgency,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string Currency,
    string Status,
    string[] RequestedProviderIds,
    string[] AttachmentStorageKeys,
    int QuoteCount,
    DateTime SubmittedUtc,
    DateTime UpdatedUtc,
    DateTime? ExpiresAtUtc,
    DateTime? ClosedUtc,
    string? AcceptedQuoteId,
    string? AcceptedBookingId);

public sealed record ProviderQuoteInboxItemResponse(
    string QuoteRequestId,
    string CustomerUserId,
    string CategoryId,
    string CategoryName,
    string? OfferingId,
    string CoverageZoneCode,
    DateTime PreferredStartsAtUtc,
    DateTime PreferredEndsAtUtc,
    string Description,
    string Urgency,
    decimal? BudgetMin,
    decimal? BudgetMax,
    string Currency,
    string Status,
    bool AlreadyQuoted,
    int QuoteCount,
    DateTime SubmittedUtc,
    DateTime? ExpiresAtUtc);

public sealed record SubmitProviderQuoteRequest(
    decimal PriceEstimate,
    string Currency,
    DateTime TimelineStartsAtUtc,
    DateTime TimelineEndsAtUtc,
    string? Notes,
    bool VisitRequired,
    string? IdempotencyKey);

public sealed record QuoteComparisonItemResponse(
    string QuoteId,
    string QuoteRequestId,
    string ProviderId,
    string ProviderUserId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string ProviderBusinessName,
    string CustomerVisibleTrustSummary,
    string[] TrustBadges,
    bool IsVerified,
    decimal PriceEstimate,
    string Currency,
    DateTime TimelineStartsAtUtc,
    DateTime TimelineEndsAtUtc,
    string Notes,
    bool VisitRequired,
    string Status,
    DateTime SubmittedUtc,
    DateTime UpdatedUtc,
    string ConversationEntityType,
    string ConversationEntityId);

public sealed record QuoteComparisonResponse(
    QuoteRequestSummaryResponse QuoteRequest,
    QuoteComparisonItemResponse[] Quotes,
    BookingSummaryResponse? AcceptedBooking);

public sealed record AcceptQuoteRequest(
    string QuoteId,
    string? IdempotencyKey);

public sealed record BookingAddressRequest(
    string Line1,
    string? Line2,
    string City,
    string Region,
    string PostalCode,
    string CountryCode,
    string AddressType);

public sealed record CreateInstantBookingRequest(
    string OfferingId,
    string CoverageZoneCode,
    DateTime ScheduledStartsAtUtc,
    DateTime ScheduledEndsAtUtc,
    BookingAddressRequest Address,
    string? CustomerNotes,
    string? IdempotencyKey);

public sealed record ConfirmCustomerBookingRequest(
    BookingAddressRequest Address,
    string? CustomerNotes,
    string? IdempotencyKey);

public sealed record CancelBookingRequest(
    string Reason,
    string? IdempotencyKey);

public sealed record RescheduleBookingRequest(
    DateTime RequestedStartsAtUtc,
    DateTime RequestedEndsAtUtc,
    string? Note,
    string? IdempotencyKey);

public sealed record ProviderBookingDecisionRequest(
    string? Notes,
    string? IdempotencyKey);

public sealed record RejectBookingRequest(
    string Reason,
    string? IdempotencyKey);

public sealed record UploadBookingEvidenceRequest(
    string[] StorageKeys,
    string? IdempotencyKey);

public sealed record CompleteBookingRequest(
    string CompletionSummary,
    string[] StorageKeys,
    string? IdempotencyKey);

public sealed record BookingSummaryResponse(
    string Id,
    string Source,
    string? QuoteId,
    string? QuoteRequestId,
    string? OfferingId,
    string CategoryId,
    string ServiceTitle,
    string CustomerId,
    string ProviderId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string CoverageZoneCode,
    string Status,
    DateTime ScheduledStartsAtUtc,
    DateTime ScheduledEndsAtUtc,
    decimal PriceAmount,
    string Currency,
    bool VisitRequired,
    DateTime CreatedUtc);

public sealed record BookingAddressResponse(
    string Line1,
    string? Line2,
    string City,
    string Region,
    string PostalCode,
    string CountryCode,
    string AddressType);

public sealed record BookingStatusHistoryItemResponse(
    string Status,
    string Actor,
    string Action,
    string? Note,
    DateTime ChangedUtc);

public sealed record BookingRescheduleProposalResponse(
    string RequestedBy,
    DateTime RequestedStartsAtUtc,
    DateTime RequestedEndsAtUtc,
    string? Note,
    string ReturnStatus,
    DateTime CreatedUtc);

public sealed record BookingAvailableActionsResponse(
    bool CanConfirmByCustomer,
    bool CanCancelByCustomer,
    bool CanRequestCustomerReschedule,
    bool CanAcceptCustomerReschedule,
    bool CanDeclineCustomerReschedule,
    bool CanCreateReview,
    bool CanAcceptByProvider,
    bool CanRejectByProvider,
    bool CanRequestProviderReschedule,
    bool CanAcceptProviderReschedule,
    bool CanDeclineProviderReschedule,
    bool CanStartByProvider,
    bool CanUploadEvidenceByProvider,
    bool CanCompleteByProvider);

public sealed record BookingDetailResponse(
    string Id,
    string Source,
    string? QuoteId,
    string? QuoteRequestId,
    string? OfferingId,
    string CategoryId,
    string ServiceTitle,
    string CustomerId,
    string ProviderId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string CoverageZoneCode,
    DateTime ScheduledStartsAtUtc,
    DateTime ScheduledEndsAtUtc,
    BookingAddressResponse? ServiceAddress,
    decimal PriceAmount,
    string Currency,
    string PricingModel,
    bool VisitRequired,
    string CustomerNotes,
    string ProviderNotes,
    string Status,
    DateTime CreatedUtc,
    DateTime UpdatedUtc,
    DateTime? ConfirmedUtc,
    DateTime? StartedUtc,
    DateTime? CompletedUtc,
    DateTime? CancelledUtc,
    string? CancellationReason,
    string? CompletionSummary,
    string[] CompletionEvidenceStorageKeys,
    BookingRescheduleProposalResponse? ActiveRescheduleProposal,
    BookingStatusHistoryItemResponse[] StatusHistory,
    BookingAvailableActionsResponse AvailableActions);

public sealed record ProviderBookingScheduleResponse(
    AvailabilityWindowInput[] WeeklyWindows,
    TimeRangeInput[] BlockedPeriods,
    BookingSummaryResponse[] ScheduledBookings);
