using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

namespace ServiceMarketplace.Web.Professional.Components.Pages;

public partial class Offerings
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected ProviderOfferingEditorModel Editor { get; } = new();
    protected List<ServiceCategoryResponse> Categories { get; } = [];
    protected List<ProviderOfferingSummaryResponse> OfferingItems { get; } = [];

    protected override async Task OnInitializedAsync() => await LoadAsync();

    protected async Task SelectOfferingAsync(string offeringId)
    {
        var offering = OfferingItems.FirstOrDefault(item => string.Equals(item.Id, offeringId, StringComparison.OrdinalIgnoreCase));
        if (offering is not null)
        {
            Apply(offering);
            StatusMessage = $"Loaded offering '{offering.Title}' into the editor.";
        }

        await Task.CompletedTask;
    }

    protected async Task SaveAsync()
    {
        await ExecuteAsync(async accessToken =>
        {
            var request = BuildRequest();
            var result = string.IsNullOrWhiteSpace(Editor.Id)
                ? await AuthApiClient.CreateProviderOfferingAsync(accessToken, request, CancellationToken.None)
                : await AuthApiClient.UpdateProviderOfferingAsync(accessToken, Editor.Id, request, CancellationToken.None);

            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            var savedOffering = result.Value!;
            Apply(savedOffering);
            StatusMessage = $"Offering '{savedOffering.Title}' was saved.";
            await LoadOfferingsAsync(accessToken);
        });
    }

    protected async Task ResetEditorAsync()
    {
        ResetEditor();
        StatusMessage = "The offering editor was reset.";
        await Task.CompletedTask;
    }

    protected async Task ChangeStatusAsync(OfferingStatusActionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OfferingId))
        {
            return;
        }

        await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.ChangeProviderOfferingStatusAsync(accessToken, request.OfferingId, new ChangeServiceOfferingStatusRequest(request.Status), CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            var updatedOffering = result.Value!;
            Apply(updatedOffering);
            StatusMessage = $"Offering status changed to {updatedOffering.Status}.";
            await LoadOfferingsAsync(accessToken);
        });
    }

    private async Task LoadAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;

        var categoriesResult = await AuthApiClient.ListMarketplaceCategoriesAsync(CancellationToken.None);
        if (categoriesResult.IsFailure)
        {
            ErrorMessage = categoriesResult.Error!.Message;
            IsLoaded = true;
            return;
        }

        var categories = categoriesResult.Value!;
        Categories.Clear();
        Categories.AddRange(categories);

        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated professional session.";
            IsLoaded = true;
            return;
        }

        await LoadOfferingsAsync(accessToken);
        IsLoaded = true;
    }

    private async Task LoadOfferingsAsync(string accessToken)
    {
        var offeringsResult = await AuthApiClient.ListCurrentProviderOfferingsAsync(accessToken, CancellationToken.None);
        if (offeringsResult.IsFailure)
        {
            ErrorMessage = offeringsResult.Error!.Message;
            return;
        }

        OfferingItems.Clear();
        OfferingItems.AddRange(offeringsResult.Value!);
    }

    private async Task ExecuteAsync(Func<string, Task> operation)
    {
        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = null;

        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated professional session.";
            IsBusy = false;
            return;
        }

        await operation(accessToken);
        IsBusy = false;
    }

    private void Apply(ProviderOfferingSummaryResponse offering)
    {
        Editor.Id = offering.Id;
        Editor.CategoryId = offering.CategoryId;
        Editor.Title = offering.Title;
        Editor.Description = offering.Description;
        Editor.PricingModel = offering.PricingModel;
        Editor.BasePriceText = offering.BasePrice?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
        Editor.MinPriceText = offering.MinPrice?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
        Editor.MaxPriceText = offering.MaxPrice?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
        Editor.Currency = offering.Currency;
        Editor.EstimatedDurationMinutesText = offering.EstimatedDurationMinutes?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        Editor.ZoneApplicabilityMode = offering.ZoneApplicabilityMode;
        Editor.AvailabilityApplicabilityMode = offering.AvailabilityApplicabilityMode;
        Editor.InstantBookEligible = offering.InstantBookEligible;
        Editor.QuoteRequired = offering.QuoteRequired;
        Editor.SearchTagsCsv = string.Join(", ", offering.SearchTags);
    }

    private void ResetEditor()
    {
        Editor.Id = string.Empty;
        Editor.CategoryId = string.Empty;
        Editor.Title = string.Empty;
        Editor.Description = string.Empty;
        Editor.PricingModel = "Fixed";
        Editor.BasePriceText = string.Empty;
        Editor.MinPriceText = string.Empty;
        Editor.MaxPriceText = string.Empty;
        Editor.Currency = "USD";
        Editor.EstimatedDurationMinutesText = string.Empty;
        Editor.ZoneApplicabilityMode = "ProviderCoverage";
        Editor.AvailabilityApplicabilityMode = "ProviderAvailability";
        Editor.InstantBookEligible = false;
        Editor.QuoteRequired = false;
        Editor.SearchTagsCsv = string.Empty;
    }

    private UpsertServiceOfferingRequest BuildRequest()
        => new(
            Editor.CategoryId,
            Editor.Title,
            Editor.Description,
            Editor.PricingModel,
            ParseNullableDecimal(Editor.BasePriceText),
            ParseNullableDecimal(Editor.MinPriceText),
            ParseNullableDecimal(Editor.MaxPriceText),
            Editor.Currency,
            ParseNullableInt(Editor.EstimatedDurationMinutesText),
            Editor.ZoneApplicabilityMode,
            Editor.AvailabilityApplicabilityMode,
            Editor.InstantBookEligible,
            Editor.QuoteRequired,
            SplitCsv(Editor.SearchTagsCsv));

    private async Task<string?> GetAccessTokenAsync()
    {
        var authState = await AuthenticationStateTask;
        return authState.User.FindFirst("sm_access_token")?.Value ?? authState.User.FindFirst(ClaimTypes.Hash)?.Value;
    }

    private static string[] SplitCsv(string csv) => csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private static decimal? ParseNullableDecimal(string value) => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : null;
    private static int? ParseNullableInt(string value) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : null;
}
