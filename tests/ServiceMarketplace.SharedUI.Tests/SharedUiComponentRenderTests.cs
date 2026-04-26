using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedUI.Components.Dialogs;
using ServiceMarketplace.SharedUI.Components.Display;
using ServiceMarketplace.SharedUI.Components.Feature.Auth;
using ServiceMarketplace.SharedUI.Components.Feature.ProviderOnboarding;
using ServiceMarketplace.SharedUI.Components.Feature.ProviderReview;
using ServiceMarketplace.SharedUI.Components.Feature.Search;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Hybrid;
using ServiceMarketplace.SharedUI.Components.Inputs;
using ServiceMarketplace.SharedUI.Components.Navigation;
using ServiceMarketplace.SharedUI.Components.Primitives;
using ServiceMarketplace.SharedUI.Components.Product;
using ServiceMarketplace.SharedUI.Components.Shells;

namespace ServiceMarketplace.SharedUI.Tests;

[TestClass]
public sealed class SharedUiComponentRenderTests
{
    [TestMethod]
    public async Task UiStatePanel_RendersLoadingState()
    {
        var html = await SharedUiRenderer.RenderAsync<UiStatePanel>(new Dictionary<string, object?>
        {
            [nameof(UiStatePanel.IsLoading)] = true,
            [nameof(UiStatePanel.LoadingText)] = "Loading provider queue..."
        });

        StringAssert.Contains(html, "Loading provider queue...");
    }

    [TestMethod]
    public async Task TrustBadgeList_RendersEmptyState_WhenNoBadgesExist()
    {
        var html = await SharedUiRenderer.RenderAsync<TrustBadgeList>(new Dictionary<string, object?>
        {
            [nameof(TrustBadgeList.Badges)] = Array.Empty<string>(),
            [nameof(TrustBadgeList.EmptyLabel)] = "Trust signals pending"
        });

        StringAssert.Contains(html, "Trust signals pending");
    }

    [TestMethod]
    public async Task LoginSurface_RendersMessage_AndFooterContent()
    {
        var html = await SharedUiRenderer.RenderAsync<LoginSurface>(new Dictionary<string, object?>
        {
            [nameof(LoginSurface.Title)] = "Customer sign in",
            [nameof(LoginSurface.Message)] = "Your account is ready.",
            [nameof(LoginSurface.ChildContent)] = (RenderFragment)(builder => builder.AddMarkupContent(0, "<form><button type=\"submit\">Sign in</button></form>")),
            [nameof(LoginSurface.FooterContent)] = (RenderFragment)(builder => builder.AddMarkupContent(0, "<a href=\"/register\">Need an account?</a>"))
        });

        StringAssert.Contains(html, "Customer sign in");
        StringAssert.Contains(html, "Your account is ready.");
        StringAssert.Contains(html, "Need an account?");
    }

    [TestMethod]
    public async Task SearchFilterPanel_RendersConfiguredActions()
    {
        var html = await SharedUiRenderer.RenderAsync<SearchFilterPanel>(new Dictionary<string, object?>
        {
            [nameof(SearchFilterPanel.Title)] = "Discovery filters",
            [nameof(SearchFilterPanel.PrimaryActionText)] = "Search providers",
            [nameof(SearchFilterPanel.SecondaryActionText)] = "Clear filters"
        });

        StringAssert.Contains(html, "Discovery filters");
        StringAssert.Contains(html, "Search providers");
        StringAssert.Contains(html, "Clear filters");
    }

    [TestMethod]
    public async Task SearchResultCard_RendersTrustBadges_AndPrice()
    {
        var html = await SharedUiRenderer.RenderAsync<SearchResultCard>(new Dictionary<string, object?>
        {
            [nameof(SearchResultCard.Title)] = "Caracas Premium Cleaning",
            [nameof(SearchResultCard.Summary)] = "Residential and light commercial cleaning.",
            [nameof(SearchResultCard.PriceLabel)] = "$25 / hour",
            [nameof(SearchResultCard.CoverageLabel)] = "Caracas West",
            [nameof(SearchResultCard.TrustBadges)] = new[] { "Verified provider", "Address verified" },
            [nameof(SearchResultCard.VerificationTone)] = StatusBadgeTone.Success,
            [nameof(SearchResultCard.VerificationStatus)] = "Approved"
        });

        StringAssert.Contains(html, "Caracas Premium Cleaning");
        StringAssert.Contains(html, "Verified provider");
        StringAssert.Contains(html, "$25 / hour");
    }

    [TestMethod]
    public async Task ProviderOnboardingEditor_RendersStatuses_AndDocuments()
    {
        var html = await SharedUiRenderer.RenderAsync<ProviderOnboardingEditor>(new Dictionary<string, object?>
        {
            [nameof(ProviderOnboardingEditor.IsLoaded)] = true,
            [nameof(ProviderOnboardingEditor.State)] = new ProviderOnboardingFormModel
            {
                DisplayName = "Maria Perez",
                PublicDisplayName = "Perez Home Services",
                LegalBusinessName = "Perez Home Services LLC",
                PortfolioTitle = "Kitchen deep cleaning",
                PortfolioSummary = "Premium residential cleaning packages.",
                DocumentFileName = "license.pdf",
                DocumentStorageKey = "providers/docs/license-1"
            },
            [nameof(ProviderOnboardingEditor.OnboardingStatus)] = "Submitted",
            [nameof(ProviderOnboardingEditor.VerificationStatus)] = "UnderReview",
            [nameof(ProviderOnboardingEditor.TrustBadges)] = new[] { "Documents uploaded" },
            [nameof(ProviderOnboardingEditor.Documents)] =
                new[]
                {
                    new ProviderDocumentResponse(
                        "doc-1",
                        "License",
                        "license.pdf",
                        "application/pdf",
                        "providers/docs/license-1",
                        2048,
                        "Pending",
                        null,
                        DateTime.UtcNow,
                        null)
                }
        });

        StringAssert.Contains(html, "Onboarding status");
        StringAssert.Contains(html, "Submitted");
        StringAssert.Contains(html, "license.pdf");
        StringAssert.Contains(html, "Documents uploaded");
    }

    [TestMethod]
    public async Task ProviderReviewWorkspace_RendersQueue_AndSelectedSubmission()
    {
        var queueItem = new ProviderReviewQueueItemResponse(
            "provider-1",
            "user-1",
            "provider@example.com",
            "Maria Perez",
            "perez-home-services",
            "Perez Home Services",
            "Submitted",
            "UnderReview",
            2,
            1,
            DateTime.UtcNow,
            DateTime.UtcNow);

        var onboarding = new ProviderOnboardingResponse(
            "provider-1",
            "user-1",
            "Maria Perez",
            "perez-home-services",
            "Perez Home Services",
            "Perez Home Services LLC",
            "VE",
            "Individual",
            ["cleaning"],
            new ProviderPricingBasisInput("Hourly", 25m, "USD", "hour"),
            "Submitted",
            "UnderReview",
            "PendingRequirements",
            false,
            true,
            ["Documents uploaded"],
            "Documents pending review.",
            [],
            null,
            DateTime.UtcNow,
            DateTime.UtcNow,
            null,
            [new CoverageZoneInput("ccs-west", "Caracas West", 10m, 20m, 15)],
            [new PortfolioItemInput("portfolio-1", "Kitchen refresh", "Detailed kitchen cleaning.")],
            [new AvailabilityWindowInput(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0))],
            [],
            [new ProviderDocumentResponse("doc-1", "License", "license.pdf", "application/pdf", "providers/docs/license-1", 2048, "Pending", null, DateTime.UtcNow, null)]);

        var html = await SharedUiRenderer.RenderAsync<ProviderReviewWorkspace>(new Dictionary<string, object?>
        {
            [nameof(ProviderReviewWorkspace.IsLoaded)] = true,
            [nameof(ProviderReviewWorkspace.QueueItems)] = new[] { queueItem },
            [nameof(ProviderReviewWorkspace.SelectedReview)] = new ProviderReviewSubmissionResponse(queueItem, onboarding),
            [nameof(ProviderReviewWorkspace.ReviewNotes)] = "Looks complete.",
            [nameof(ProviderReviewWorkspace.InternalRiskNote)] = "Low risk."
        });

        StringAssert.Contains(html, "Provider review queue");
        StringAssert.Contains(html, "Perez Home Services");
        StringAssert.Contains(html, "Looks complete.");
        StringAssert.Contains(html, "Approve");
    }

    [TestMethod]
    public async Task ConfirmActionDialog_RendersConfiguredText()
    {
        var html = await SharedUiRenderer.RenderAsync<ConfirmActionDialog>(new Dictionary<string, object?>
        {
            [nameof(ConfirmActionDialog.Visible)] = true,
            [nameof(ConfirmActionDialog.Title)] = "Approve provider",
            [nameof(ConfirmActionDialog.Message)] = "Confirm provider approval before publishing trust signals.",
            [nameof(ConfirmActionDialog.ConfirmText)] = "Approve",
            [nameof(ConfirmActionDialog.CancelText)] = "Go back"
        });

        StringAssert.Contains(html, "Approve provider");
        StringAssert.Contains(html, "Confirm provider approval before publishing trust signals.");
        StringAssert.Contains(html, "Approve");
        StringAssert.Contains(html, "Go back");
    }

    [TestMethod]
    public async Task CustomerAppShell_RendersNavigation_AndContent()
    {
        var html = await SharedUiRenderer.RenderAsync<CustomerAppShell>(new Dictionary<string, object?>
        {
            [nameof(CustomerAppShell.Title)] = "Bookings",
            [nameof(CustomerAppShell.Subtitle)] = "Manage active commitments.",
            [nameof(CustomerAppShell.NavigationItems)] =
                new[]
                {
                    new AppNavItem("Discover", "/", null, null, false),
                    new AppNavItem("Bookings", "/bookings", null, null, true)
                },
            [nameof(CustomerAppShell.ChildContent)] = (RenderFragment)(builder => builder.AddMarkupContent(0, "<div>Customer shell body</div>"))
        });

        StringAssert.Contains(html, "Bookings");
        StringAssert.Contains(html, "Discover");
        StringAssert.Contains(html, "Customer shell body");
    }

    [TestMethod]
    public async Task ServiceCard_RendersProductFacingMetadata()
    {
        var html = await SharedUiRenderer.RenderAsync<ServiceCard>(new Dictionary<string, object?>
        {
            [nameof(ServiceCard.Title)] = "Recurring home cleaning",
            [nameof(ServiceCard.ProviderName)] = "Provider Clean",
            [nameof(ServiceCard.Summary)] = "Weekly recurring residential cleaning.",
            [nameof(ServiceCard.PriceLabel)] = "$80",
            [nameof(ServiceCard.AvailabilityText)] = "Caracas West",
            [nameof(ServiceCard.Rating)] = 4.8m,
            [nameof(ServiceCard.ReviewCount)] = 12,
            [nameof(ServiceCard.Badge)] = "Verified",
            [nameof(ServiceCard.TrustBadges)] = new[] { "Verified provider", "Insured" },
            [nameof(ServiceCard.PrimaryActionText)] = "View provider profile"
        });

        StringAssert.Contains(html, "Recurring home cleaning");
        StringAssert.Contains(html, "Provider Clean");
        StringAssert.Contains(html, "View provider profile");
        StringAssert.Contains(html, "Verified provider");
    }

    [TestMethod]
    public async Task DiscoveryFilterBar_RendersWrappedControls()
    {
        var html = await SharedUiRenderer.RenderAsync<DiscoveryFilterBar>(new Dictionary<string, object?>
        {
            [nameof(DiscoveryFilterBar.Query)] = "cleaning",
            [nameof(DiscoveryFilterBar.CategoryOptions)] = new[] { new SelectInputOption("cleaning", "Cleaning") },
            [nameof(DiscoveryFilterBar.DayOptions)] = new[] { new SelectInputOption("1", "Monday") },
            [nameof(DiscoveryFilterBar.SortOptions)] = new[] { new SelectInputOption("price_asc", "Price low to high") }
        });

        StringAssert.Contains(html, "Discovery filters");
        StringAssert.Contains(html, "Search query");
        StringAssert.Contains(html, "Verified providers only");
    }

    [TestMethod]
    public async Task IncidentWorkspace_RendersTableAndSummary()
    {
        var html = await SharedUiRenderer.RenderAsync<IncidentWorkspace>(new Dictionary<string, object?>
        {
            [nameof(IncidentWorkspace.Items)] =
                new[]
                {
                    new IncidentWorkspaceItemModel("incident-1", "Address mismatch", "High", "Open", "Ops", "2026-04-14 09:00 UTC")
                },
            [nameof(IncidentWorkspace.SelectedItem)] = new IncidentWorkspaceItemModel("incident-1", "Address mismatch", "High", "Open", "Ops", "2026-04-14 09:00 UTC")
        });

        StringAssert.Contains(html, "Incident workspace");
        StringAssert.Contains(html, "Address mismatch");
        StringAssert.Contains(html, "Operational incident summary");
    }
}
