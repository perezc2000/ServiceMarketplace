using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Marketplace;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Web.Customer.Components.Pages;

public partial class Quotes
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected CustomerQuoteRequestEditorModel Editor { get; } = new();
    protected List<ServiceCategoryResponse> Categories { get; } = [];
    protected List<QuoteRequestSummaryResponse> QuoteRequests { get; } = [];

    protected override async Task OnInitializedAsync()
    {
        ResetEditor();
        await LoadAsync();
    }

    protected async Task SubmitAsync()
    {
        await ExecuteAsync(async accessToken =>
        {
            var requestResult = BuildRequest();
            if (requestResult.IsFailure)
            {
                ErrorMessage = requestResult.Error!.Message;
                return;
            }

            var result = await AuthApiClient.CreateCustomerQuoteRequestAsync(accessToken, requestResult.Value!, CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            StatusMessage = "Quote request submitted.";
            ResetEditor();
            await LoadRequestsAsync(accessToken);
        });
    }

    protected Task OpenComparisonAsync(string quoteRequestId)
    {
        NavigationManager.NavigateTo($"/quotes/{quoteRequestId}");
        return Task.CompletedTask;
    }

    protected async Task CancelAsync(string quoteRequestId)
    {
        await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.CancelCustomerQuoteRequestAsync(accessToken, quoteRequestId, CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            StatusMessage = "Quote request cancelled.";
            await LoadRequestsAsync(accessToken);
        });
    }

    private async Task LoadAsync()
    {
        var categoryResult = await AuthApiClient.ListMarketplaceCategoriesAsync(CancellationToken.None);
        if (categoryResult.IsFailure)
        {
            ErrorMessage = categoryResult.Error!.Message;
            IsLoaded = true;
            return;
        }

        Categories.Clear();
        Categories.AddRange(categoryResult.Value!);

        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated customer session.";
            IsLoaded = true;
            return;
        }

        await LoadRequestsAsync(accessToken);
        IsLoaded = true;
    }

    private async Task LoadRequestsAsync(string accessToken)
    {
        var result = await AuthApiClient.ListCustomerQuoteRequestsAsync(accessToken, CancellationToken.None);
        if (result.IsFailure)
        {
            ErrorMessage = result.Error!.Message;
            return;
        }

        QuoteRequests.Clear();
        QuoteRequests.AddRange(result.Value!);
    }

    private async Task ExecuteAsync(Func<string, Task> operation)
    {
        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = null;

        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated customer session.";
            IsBusy = false;
            return;
        }

        await operation(accessToken);
        IsBusy = false;
    }

    private Result<CreateQuoteRequestRequest> BuildRequest()
    {
        if (!DateTime.TryParse(Editor.PreferredStartsAtUtcText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var startsAtUtc)
            || !DateTime.TryParse(Editor.PreferredEndsAtUtcText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var endsAtUtc))
        {
            return Result<CreateQuoteRequestRequest>.Failure(new ServiceMarketplace.SharedKernel.Results.Error("app.quote_request.datetime_invalid", "Preferred timing must be valid UTC timestamps."));
        }

        return Result<CreateQuoteRequestRequest>.Success(new CreateQuoteRequestRequest(
            Editor.CategoryId,
            Normalize(Editor.OfferingId),
            Editor.CoverageZoneCode,
            DateTime.SpecifyKind(startsAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(endsAtUtc, DateTimeKind.Utc),
            Editor.Description,
            Editor.Urgency,
            ParseNullableDecimal(Editor.BudgetMinText),
            ParseNullableDecimal(Editor.BudgetMaxText),
            Editor.Currency,
            SplitCsv(Editor.AttachmentStorageKeysCsv),
            SplitCsv(Editor.RequestedProviderIdsCsv),
            AppAuthApiClient.CreateIdempotencyKey("quote-request")));
    }

    private void ResetEditor()
    {
        var now = DateTime.UtcNow;
        Editor.CategoryId = string.Empty;
        Editor.OfferingId = string.Empty;
        Editor.CoverageZoneCode = string.Empty;
        Editor.PreferredStartsAtUtcText = now.AddDays(1).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        Editor.PreferredEndsAtUtcText = now.AddDays(1).AddHours(2).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        Editor.Description = string.Empty;
        Editor.Urgency = "Standard";
        Editor.BudgetMinText = string.Empty;
        Editor.BudgetMaxText = string.Empty;
        Editor.Currency = "USD";
        Editor.RequestedProviderIdsCsv = string.Empty;
        Editor.AttachmentStorageKeysCsv = string.Empty;
    }

    private async Task<string?> GetAccessTokenAsync()
    {
        var authState = await AuthenticationStateTask;
        return authState.User.FindFirst("sm_access_token")?.Value ?? authState.User.FindFirst(ClaimTypes.Hash)?.Value;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string[] SplitCsv(string csv) => csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private static decimal? ParseNullableDecimal(string value) => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : null;
}
