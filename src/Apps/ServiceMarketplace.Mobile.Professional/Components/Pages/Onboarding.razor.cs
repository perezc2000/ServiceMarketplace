using System.Globalization;
using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedUI.Components.Feature.ProviderOnboarding;

namespace ServiceMarketplace.Mobile.Professional.Components.Pages;

public partial class Onboarding
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [Inject] private AppAuthSessionStore SessionStore { get; set; } = default!;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected string OnboardingStatus { get; private set; } = "Draft";
    protected string VerificationStatus { get; private set; } = "Pending";
    protected string[] TrustBadges { get; private set; } = [];
    protected ProviderOnboardingFormModel Form { get; } = new();
    protected List<ProviderDocumentResponse> Documents { get; } = [];

    protected override async Task OnInitializedAsync() => await LoadAsync();

    protected async Task SaveAsync() => await ExecuteAsync(async token =>
    {
        var result = await AuthApiClient.UpdateProviderOnboardingAsync(token, BuildRequest(), CancellationToken.None, SessionStore.PartiesBaseUrl);
        if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
        Apply(result.Value!);
        StatusMessage = "Provider onboarding details were saved.";
    });

    protected async Task UploadDocumentAsync() => await ExecuteAsync(async token =>
    {
        var result = await AuthApiClient.UploadProviderDocumentAsync(token, new UploadProviderDocumentRequest(Form.DocumentType, Form.DocumentFileName, Form.DocumentContentType, Form.DocumentStorageKey, ParseLong(Form.DocumentContentLengthText, 1), AppAuthApiClient.CreateIdempotencyKey("provider-document")), CancellationToken.None, SessionStore.PartiesBaseUrl);
        if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
        StatusMessage = $"Attached {result.Value!.DocumentType} document metadata.";
        await LoadAsync();
    });

    protected async Task SubmitForReviewAsync() => await ExecuteAsync(async token =>
    {
        var result = await AuthApiClient.SubmitProviderForReviewAsync(token, new SubmitProviderOnboardingRequest(AppAuthApiClient.CreateIdempotencyKey("provider-submit")), CancellationToken.None, SessionStore.PartiesBaseUrl);
        if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
        Apply(result.Value!);
        StatusMessage = "Provider onboarding was submitted for review.";
    });

    private async Task LoadAsync() => await ExecuteAsync(async token =>
    {
        var result = await AuthApiClient.GetCurrentProviderOnboardingAsync(token, CancellationToken.None, SessionStore.PartiesBaseUrl);
        if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
        Apply(result.Value!);
        IsLoaded = true;
    }, loadOnly: true);

    private async Task ExecuteAsync(Func<string, Task> operation, bool loadOnly = false)
    {
        IsBusy = !loadOnly;
        ErrorMessage = null;
        if (!loadOnly) { StatusMessage = null; }
        var accessToken = SessionStore.Session?.AccessToken;
        if (string.IsNullOrWhiteSpace(accessToken)) { ErrorMessage = "This page requires an authenticated professional session."; IsBusy = false; return; }
        await operation(accessToken);
        IsBusy = false;
    }

    private void Apply(ProviderOnboardingResponse response)
    {
        Form.DisplayName = response.DisplayName;
        Form.PublicSlug = response.PublicSlug;
        Form.PublicDisplayName = response.PublicDisplayName;
        Form.LegalBusinessName = response.LegalBusinessName;
        Form.TaxResidenceCountryCode = response.TaxResidenceCountryCode;
        Form.BusinessType = response.BusinessType;
        Form.ServiceCategoryCodesCsv = string.Join(", ", response.ServiceCategoryCodes);
        Form.PricingModel = response.PricingBasis.PricingModel;
        Form.StartingPriceAmountText = response.PricingBasis.StartingPriceAmount?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
        Form.StartingPriceCurrency = response.PricingBasis.StartingPriceCurrency ?? "USD";
        Form.PricingUnitLabel = response.PricingBasis.UnitLabel ?? string.Empty;
        Form.PayoutReadiness = response.PayoutReadiness;
        OnboardingStatus = response.OnboardingStatus;
        VerificationStatus = response.VerificationStatus;
        TrustBadges = response.TrustBadges;
        var primaryZone = response.CoverageZones.FirstOrDefault();
        Form.CoverageZoneCode = primaryZone?.ZoneCode ?? string.Empty;
        Form.CoverageZoneDisplayName = primaryZone?.DisplayName ?? string.Empty;
        Form.CoverageLatitudeText = primaryZone?.Latitude.ToString(CultureInfo.InvariantCulture) ?? "0";
        Form.CoverageLongitudeText = primaryZone?.Longitude.ToString(CultureInfo.InvariantCulture) ?? "0";
        Form.CoverageRadiusText = primaryZone?.RadiusKilometers.ToString(CultureInfo.InvariantCulture) ?? "10";
        var primaryAvailability = response.WeeklyWindows.FirstOrDefault();
        Form.AvailabilityDayOfWeek = primaryAvailability?.DayOfWeek.ToString() ?? DayOfWeek.Monday.ToString();
        Form.AvailabilityStartsAtValue = primaryAvailability?.StartsAtLocalTime ?? new TimeOnly(9, 0);
        Form.AvailabilityEndsAtValue = primaryAvailability?.EndsAtLocalTime ?? new TimeOnly(17, 0);
        var primaryPortfolio = response.PortfolioItems.FirstOrDefault();
        Form.PortfolioTitle = primaryPortfolio?.Title ?? string.Empty;
        Form.PortfolioSummary = primaryPortfolio?.Summary ?? string.Empty;
        Documents.Clear();
        Documents.AddRange(response.Documents);
    }

    private UpdateProviderProfileRequest BuildRequest()
        => new(
            Form.DisplayName,
            Form.PublicSlug,
            Form.PublicDisplayName,
            Form.LegalBusinessName,
            Form.TaxResidenceCountryCode,
            Form.BusinessType,
            SplitCsv(Form.ServiceCategoryCodesCsv),
            new ProviderPricingBasisInput(Form.PricingModel, ParseNullableDecimal(Form.StartingPriceAmountText), string.IsNullOrWhiteSpace(Form.StartingPriceCurrency) ? null : Form.StartingPriceCurrency, string.IsNullOrWhiteSpace(Form.PricingUnitLabel) ? null : Form.PricingUnitLabel),
            Form.PayoutReadiness,
            string.IsNullOrWhiteSpace(Form.CoverageZoneCode) ? [] : [new CoverageZoneInput(Form.CoverageZoneCode, Form.CoverageZoneDisplayName, ParseDecimal(Form.CoverageLatitudeText), ParseDecimal(Form.CoverageLongitudeText), (int)ParseLong(Form.CoverageRadiusText, 10))],
            string.IsNullOrWhiteSpace(Form.PortfolioTitle) ? [] : [new PortfolioItemInput(Guid.NewGuid().ToString("N"), Form.PortfolioTitle, Form.PortfolioSummary)],
            [new AvailabilityWindowInput(Enum.Parse<DayOfWeek>(Form.AvailabilityDayOfWeek, true), Form.AvailabilityStartsAtValue, Form.AvailabilityEndsAtValue)],
            []);

    private static string[] SplitCsv(string csv) => csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private static decimal ParseDecimal(string value) => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : 0m;
    private static decimal? ParseNullableDecimal(string value) => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : null;
    private static long ParseLong(string value, long fallback) => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : fallback;
}


