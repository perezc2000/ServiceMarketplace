using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Parties;

namespace ServiceMarketplace.Web.Admin.Components.Pages;

public partial class ProviderReviews
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected List<ProviderReviewQueueItemResponse> QueueItems { get; } = [];
    protected ProviderReviewSubmissionResponse? SelectedReview { get; private set; }
    protected string ReviewNotes { get; set; } = string.Empty;
    protected string InternalRiskNote { get; set; } = string.Empty;

    protected override async Task OnInitializedAsync() => await LoadQueueAsync();

    protected async Task SelectProviderAsync(string providerProfileId)
    {
        await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.GetProviderReviewSubmissionAsync(accessToken, providerProfileId, CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            SelectedReview = result.Value!;
            ReviewNotes = SelectedReview.Onboarding.ReviewNotes ?? string.Empty;
            InternalRiskNote = string.Empty;
        });
    }

    protected async Task ApplyReviewActionAsync(string action)
    {
        if (SelectedReview is null)
        {
            return;
        }

        await ExecuteAsync(async accessToken =>
        {
            var approvedDocumentIds = action == "approve"
                ? SelectedReview.Onboarding.Documents.Where(document => string.Equals(document.VerificationStatus, "Pending", StringComparison.OrdinalIgnoreCase)).Select(document => document.Id).ToArray()
                : Array.Empty<string>();

            var request = new ReviewProviderVerificationRequest(action, ReviewNotes, InternalRiskNote, approvedDocumentIds, Array.Empty<string>(), AppAuthApiClient.CreateIdempotencyKey($"provider-review-{action}"));
            var result = await AuthApiClient.ReviewProviderAsync(accessToken, SelectedReview.QueueItem.ProviderProfileId, request, CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            SelectedReview = result.Value!;
            StatusMessage = $"Provider review action '{action}' completed.";
            await LoadQueueAsync();
        });
    }

    private async Task LoadQueueAsync()
    {
        await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.ListProviderReviewQueueAsync(accessToken, CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            QueueItems.Clear();
            QueueItems.AddRange(result.Value!);
            if (SelectedReview is not null)
            {
                var matching = QueueItems.FirstOrDefault(item => string.Equals(item.ProviderProfileId, SelectedReview.QueueItem.ProviderProfileId, StringComparison.OrdinalIgnoreCase));
                if (matching is null)
                {
                    SelectedReview = null;
                }
            }

            IsLoaded = true;
        }, loadOnly: true);
    }

    private async Task ExecuteAsync(Func<string, Task> operation, bool loadOnly = false)
    {
        IsBusy = !loadOnly;
        ErrorMessage = null;
        if (!loadOnly)
        {
            StatusMessage = null;
        }

        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated admin session.";
            IsBusy = false;
            return;
        }

        await operation(accessToken);
        IsBusy = false;
    }

    private async Task<string?> GetAccessTokenAsync()
    {
        var authState = await AuthenticationStateTask;
        return authState.User.FindFirst("sm_access_token")?.Value ?? authState.User.FindFirst(ClaimTypes.Hash)?.Value;
    }

    protected void SetReviewNotes(string value) => ReviewNotes = value;
    protected void SetInternalRiskNote(string value) => InternalRiskNote = value;
}

