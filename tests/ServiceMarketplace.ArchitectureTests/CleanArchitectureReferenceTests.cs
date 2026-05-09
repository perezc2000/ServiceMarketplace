using System.Xml.Linq;

namespace ServiceMarketplace.ArchitectureTests;

[TestClass]
public class CleanArchitectureReferenceTests
{
    private static readonly string RepositoryRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static readonly ModuleRule[] ModuleRules =
    [
        new("Identity"),
        new("Parties"),
        new("Marketplace"),
        new("Booking"),
        new("Reputation"),
        new("Messaging"),
        new("Commerce"),
        new("Notifications"),
        new("Support"),
        new("Compliance"),
        new("Intelligence")
    ];

    [TestMethod]
    public void Solution_IncludesAllExpectedProjects()
    {
        var solutionPath = Path.Combine(RepositoryRoot, "ServiceMarketplace.sln");
        Assert.IsTrue(File.Exists(solutionPath), $"Solution file was not found: {solutionPath}");

        var solutionContent = File.ReadAllText(solutionPath);
        var expectedProjects = new[]
        {
            "ServiceMarketplace.AppHost",
            "ServiceMarketplace.ServiceDefaults",
            "ServiceMarketplace.SharedKernel",
            "ServiceMarketplace.Contracts",
            "ServiceMarketplace.AppFoundation",
            "ServiceMarketplace.SharedUI",
            "ServiceMarketplace.Web.Admin",
            "ServiceMarketplace.Web.Customer",
            "ServiceMarketplace.Web.Professional",
            "ServiceMarketplace.Mobile.Admin",
            "ServiceMarketplace.Mobile.Customer",
            "ServiceMarketplace.Mobile.Professional",
            "ServiceMarketplace.Commerce.Worker",
            "ServiceMarketplace.Intelligence.Worker",
            "ServiceMarketplace.Notifications.Worker",
            "ServiceMarketplace.Api.Tests",
            "ServiceMarketplace.ArchitectureTests",
            "ServiceMarketplace.SharedUI.Tests",
            "ServiceMarketplace.SharedKernel.Tests",
            "ServiceMarketplace.CoreDomain.Tests",
            "ServiceMarketplace.Booking.Domain",
            "ServiceMarketplace.Booking.Application",
            "ServiceMarketplace.Booking.Infrastructure",
            "ServiceMarketplace.Booking.Api",
            "ServiceMarketplace.Reputation.Domain",
            "ServiceMarketplace.Reputation.Application",
            "ServiceMarketplace.Reputation.Infrastructure",
            "ServiceMarketplace.Reputation.Api",
            "ServiceMarketplace.Messaging.Domain",
            "ServiceMarketplace.Messaging.Application",
            "ServiceMarketplace.Messaging.Infrastructure",
            "ServiceMarketplace.Messaging.Api"
        };

        foreach (var expectedProject in expectedProjects)
        {
            StringAssert.Contains(solutionContent, expectedProject, $"Expected the solution to include {expectedProject}.");
        }
    }

    [TestMethod]
    public void DomainProjects_ReferenceOnlySharedKernelWhenTheyHaveProjectReferences()
    {
        foreach (var rule in ModuleRules)
        {
            var references = GetProjectReferences(rule.DomainProjectPath);
            CollectionAssert.IsSubsetOf(references, new[] { "ServiceMarketplace.SharedKernel" }, $"Unexpected project references found in {rule.DomainProjectName}.");
        }
    }

    [TestMethod]
    public void ApplicationProjects_ReferenceOwnDomainAndOnlyAllowedSharedProjects()
    {
        foreach (var rule in ModuleRules)
        {
            var references = GetProjectReferences(rule.ApplicationProjectPath);
            CollectionAssert.Contains(references, rule.DomainProjectName, $"Expected {rule.ApplicationProjectName} to reference its own domain project.");

            var allowedReferences = new[]
            {
                rule.DomainProjectName,
                "ServiceMarketplace.SharedKernel",
                "ServiceMarketplace.Contracts"
            };

            CollectionAssert.IsSubsetOf(references, allowedReferences, $"Unexpected project references found in {rule.ApplicationProjectName}.");
            AssertContainsNoForbiddenApplicationReferences(references, rule.ApplicationProjectName);
        }
    }

    [TestMethod]
    public void InfrastructureProjects_ReferenceOnlyOwnApplicationOwnDomainAndSharedProjects()
    {
        foreach (var rule in ModuleRules)
        {
            var references = GetProjectReferences(rule.InfrastructureProjectPath);
            CollectionAssert.Contains(references, rule.ApplicationProjectName, $"Expected {rule.InfrastructureProjectName} to reference its own application project.");
            CollectionAssert.Contains(references, rule.DomainProjectName, $"Expected {rule.InfrastructureProjectName} to reference its own domain project.");

            var allowedReferences = new[]
            {
                rule.ApplicationProjectName,
                rule.DomainProjectName,
                "ServiceMarketplace.SharedKernel",
                "ServiceMarketplace.Contracts"
            };

            CollectionAssert.IsSubsetOf(references, allowedReferences, $"Unexpected project references found in {rule.InfrastructureProjectName}.");
            AssertContainsNoUiOrApiReferences(references, rule.InfrastructureProjectName);
        }
    }

    [TestMethod]
    public void DomainAndApplicationProjects_AreNotReferencedByUiProjects()
    {
        foreach (var rule in ModuleRules)
        {
            AssertProjectDoesNotReference(rule.DomainProjectPath, "ServiceMarketplace.*.Api", "Domain projects must not reference API projects.");
            AssertProjectDoesNotReference(rule.DomainProjectPath, "ServiceMarketplace.Web.*", "Domain projects must not reference web projects.");
            AssertProjectDoesNotReference(rule.DomainProjectPath, "ServiceMarketplace.Mobile.*", "Domain projects must not reference mobile projects.");
            AssertProjectDoesNotReference(rule.ApplicationProjectPath, "ServiceMarketplace.*.Api", "Application projects must not reference API projects.");
            AssertProjectDoesNotReference(rule.ApplicationProjectPath, "ServiceMarketplace.Web.*", "Application projects must not reference web projects.");
            AssertProjectDoesNotReference(rule.ApplicationProjectPath, "ServiceMarketplace.Mobile.*", "Application projects must not reference mobile projects.");
        }
    }

    [TestMethod]
    public void Identity_DoesNotContain_BusinessActorUserAggregate()
    {
        var identityUserAggregatePath = Path.Combine(RepositoryRoot, "src", "Modules", "Identity", "ServiceMarketplace.Identity.Domain", "UserAggregate.cs");
        Assert.IsFalse(File.Exists(identityUserAggregatePath), "Identity must not contain a business actor User aggregate.");
    }

    [TestMethod]
    public void Marketplace_DoesNotContain_MessagingRepositories()
    {
        var marketplaceRepositoriesPath = Path.Combine(RepositoryRoot, "src", "Modules", "Marketplace", "ServiceMarketplace.Marketplace.Application", "Abstractions", "MarketplaceRepositories.cs");
        var content = File.ReadAllText(marketplaceRepositoriesPath);

        Assert.IsFalse(content.Contains("IConversationThreadRepository", StringComparison.Ordinal), "Marketplace must not own conversation repositories.");
        Assert.IsFalse(content.Contains("IMessageRepository", StringComparison.Ordinal), "Marketplace must not own message repositories.");
    }

    [TestMethod]
    public void Marketplace_Booking_And_Reputation_DoNotOwn_MessagingPersistence()
    {
        var moduleRoots = new[]
        {
            Path.Combine(RepositoryRoot, "src", "Modules", "Marketplace"),
            Path.Combine(RepositoryRoot, "src", "Modules", "Booking"),
            Path.Combine(RepositoryRoot, "src", "Modules", "Reputation")
        };

        var forbiddenTerms = new[]
        {
            "ConversationThreadDocument",
            "MessageDocument",
            "ConversationReadStateDocument",
            "IConversationReadStateRepository",
            "IMessageRealtimeNotifier"
        };

        foreach (var moduleRoot in moduleRoots)
        {
            foreach (var sourceFile in Directory.GetFiles(moduleRoot, "*.cs", SearchOption.AllDirectories))
            {
                var content = File.ReadAllText(sourceFile);
                foreach (var forbiddenTerm in forbiddenTerms)
                {
                    Assert.IsFalse(content.Contains(forbiddenTerm, StringComparison.Ordinal), $"{Path.GetFileName(moduleRoot)} must not own Messaging persistence or realtime primitives. Found {forbiddenTerm} in {sourceFile}.");
                }
            }
        }
    }

    [TestMethod]
    public void Marketplace_DoesNotContain_BookingAggregate_Or_BookingRepositories()
    {
        var marketplaceDomainRoot = Path.Combine(RepositoryRoot, "src", "Modules", "Marketplace", "ServiceMarketplace.Marketplace.Domain");
        var marketplaceRepositoriesPath = Path.Combine(RepositoryRoot, "src", "Modules", "Marketplace", "ServiceMarketplace.Marketplace.Application", "Abstractions", "MarketplaceRepositories.cs");
        var content = File.ReadAllText(marketplaceRepositoriesPath);

        Assert.IsFalse(File.Exists(Path.Combine(marketplaceDomainRoot, "Booking.cs")), "Marketplace must not own the Booking aggregate after extraction.");
        Assert.IsFalse(content.Contains("IBookingRepository", StringComparison.Ordinal), "Marketplace must not own booking repositories after extraction.");
        Assert.IsFalse(content.Contains("IReviewRepository", StringComparison.Ordinal), "Marketplace must not own booking review repositories after extraction.");
        Assert.IsFalse(content.Contains("IRatingSummaryRepository", StringComparison.Ordinal), "Marketplace must not own booking rating summary repositories after extraction.");
    }

    [TestMethod]
    public void Marketplace_SearchPersistence_DoesNotContain_ReputationTruthFields()
    {
        var schemaPath = Path.Combine(RepositoryRoot, "src", "Modules", "Marketplace", "ServiceMarketplace.Marketplace.Infrastructure", "Persistence", "MarketplaceMongoSchema.cs");
        var repositoriesPath = Path.Combine(RepositoryRoot, "src", "Modules", "Marketplace", "ServiceMarketplace.Marketplace.Infrastructure", "Persistence", "MarketplaceMongoRepositories.cs");
        var schemaContent = File.ReadAllText(schemaPath);
        var repositoriesContent = File.ReadAllText(repositoriesPath);

        Assert.IsFalse(schemaContent.Contains("public decimal? AverageRating", StringComparison.Ordinal), "Marketplace persistence must not store reputation averages.");
        Assert.IsFalse(schemaContent.Contains("public int TotalReviews", StringComparison.Ordinal), "Marketplace persistence must not store review counts.");
        Assert.IsFalse(repositoriesContent.Contains("document.AverageRating", StringComparison.Ordinal), "Marketplace persistence mapping must not read reputation averages.");
        Assert.IsFalse(repositoriesContent.Contains("document.TotalReviews", StringComparison.Ordinal), "Marketplace persistence mapping must not read review counts.");
    }

    [TestMethod]
    public void Booking_DoesNotContain_ReviewOrReputationPersistence()
    {
        var bookingDomainRoot = Path.Combine(RepositoryRoot, "src", "Modules", "Booking", "ServiceMarketplace.Booking.Domain");
        var bookingRepositoriesPath = Path.Combine(RepositoryRoot, "src", "Modules", "Booking", "ServiceMarketplace.Booking.Application", "Abstractions", "BookingRepositories.cs");
        var content = File.ReadAllText(bookingRepositoriesPath);

        Assert.IsFalse(File.Exists(Path.Combine(bookingDomainRoot, "Reviewing.cs")), "Booking must not own review aggregates after Reputation extraction.");
        Assert.IsFalse(content.Contains("IReviewRepository", StringComparison.Ordinal), "Booking must not own review repositories after Reputation extraction.");
        Assert.IsFalse(content.Contains("IRatingSummaryRepository", StringComparison.Ordinal), "Booking must not own reputation summary repositories after Reputation extraction.");
    }

    [TestMethod]
    public void Reputation_Separates_Review_From_ProviderReputationSummary()
    {
        var domainRoot = Path.Combine(RepositoryRoot, "src", "Modules", "Reputation", "ServiceMarketplace.Reputation.Domain");
        Assert.IsTrue(File.Exists(Path.Combine(domainRoot, "Review.cs")), "Reputation must keep Review in its own domain file.");
        Assert.IsTrue(File.Exists(Path.Combine(domainRoot, "ProviderReputationSummary.cs")), "Reputation must keep ProviderReputationSummary in its own domain file.");
        Assert.IsFalse(File.Exists(Path.Combine(domainRoot, "Reputation.cs")), "Legacy combined Reputation domain file should not remain after the cleanup split.");
    }

    [TestMethod]
    public void IdentityApi_DoesNotReference_PartiesProjects()
    {
        var references = GetProjectReferences("src/Modules/Identity/ServiceMarketplace.Identity.Api/ServiceMarketplace.Identity.Api.csproj");
        Assert.IsFalse(references.Contains("ServiceMarketplace.Parties.Application", StringComparer.Ordinal), "Identity.Api must not reference Parties.Application.");
        Assert.IsFalse(references.Contains("ServiceMarketplace.Parties.Infrastructure", StringComparer.Ordinal), "Identity.Api must not reference Parties.Infrastructure.");
    }

    [TestMethod]
    public void IdentityApi_DoesNotExpose_PartyOwnedRoutes()
    {
        var content = File.ReadAllText(Path.Combine(RepositoryRoot, "src", "Modules", "Identity", "ServiceMarketplace.Identity.Api", "Program.cs"));
        Assert.IsFalse(content.Contains("/register/customer", StringComparison.Ordinal), "Identity.Api must not expose customer registration routes.");
        Assert.IsFalse(content.Contains("/register/provider", StringComparison.Ordinal), "Identity.Api must not expose provider registration routes.");
        Assert.IsFalse(content.Contains("/bootstrap/admin", StringComparison.Ordinal), "Identity.Api must not expose admin bootstrap routes.");
        Assert.IsFalse(content.Contains("/customer-profile", StringComparison.Ordinal), "Identity.Api must not expose customer profile mutation routes.");
        Assert.IsFalse(content.Contains("/provider-profile", StringComparison.Ordinal), "Identity.Api must not expose provider profile mutation routes.");
    }

    [TestMethod]
    public void PartiesApi_Exposes_PartyOwnedRoutes()
    {
        var content = File.ReadAllText(Path.Combine(RepositoryRoot, "src", "Modules", "Parties", "ServiceMarketplace.Parties.Api", "Program.cs"));
        StringAssert.Contains(content, "/register/customer");
        StringAssert.Contains(content, "/register/provider");
        StringAssert.Contains(content, "/bootstrap/admin");
        StringAssert.Contains(content, "/me/customer-profile");
        StringAssert.Contains(content, "/me/provider-profile");
    }

    [TestMethod]
    public void NoGenericOperationsModuleExists()
    {
        var operationsPath = Path.Combine(RepositoryRoot, "src", "Modules", "Operations");
        Assert.IsFalse(Directory.Exists(operationsPath), "A generic Operations module should not exist.");
    }

    [TestMethod]
    public void SharedUi_Project_ReferencesOnly_UiSafeDependencies()
    {
        var references = GetProjectReferences("src/BuildingBlocks/ServiceMarketplace.SharedUI/ServiceMarketplace.SharedUI.csproj");
        CollectionAssert.AreEquivalent(new[] { "ServiceMarketplace.Contracts" }, references, "SharedUI must remain a presentation-only reuse layer.");
    }

    [TestMethod]
    public void SharedUi_Project_Uses_Syncfusion_AsItsOnlyReusableUiFramework()
    {
        var projectPath = Path.Combine(RepositoryRoot, "src", "BuildingBlocks", "ServiceMarketplace.SharedUI", "ServiceMarketplace.SharedUI.csproj");
        var content = File.ReadAllText(projectPath);

        StringAssert.Contains(content, "Syncfusion.Blazor");
        StringAssert.Contains(content, "Syncfusion.Blazor.Themes");
        Assert.IsFalse(content.Contains("MudBlazor", StringComparison.Ordinal), "SharedUI must not introduce MudBlazor references.");
    }

    [TestMethod]
    public void SharedUi_Source_DoesNotContain_MudBlazorReferences()
    {
        var sharedUiRoot = Path.Combine(RepositoryRoot, "src", "BuildingBlocks", "ServiceMarketplace.SharedUI");
        var sourceFiles = Directory.GetFiles(sharedUiRoot, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".razor", StringComparison.Ordinal) || path.EndsWith(".csproj", StringComparison.Ordinal));

        foreach (var sourceFile in sourceFiles)
        {
            var content = File.ReadAllText(sourceFile);
            Assert.IsFalse(content.Contains("MudBlazor", StringComparison.Ordinal), $"SharedUI must stay Syncfusion-only. Found MudBlazor usage in {sourceFile}.");
        }
    }

    [TestMethod]
    public void SharedUi_RazorFiles_DoNotContain_InlineStyleAttributes()
    {
        var sharedUiRoot = Path.Combine(RepositoryRoot, "src", "BuildingBlocks", "ServiceMarketplace.SharedUI");
        var razorFiles = Directory.GetFiles(sharedUiRoot, "*.razor", SearchOption.AllDirectories);

        foreach (var razorFile in razorFiles)
        {
            var content = File.ReadAllText(razorFile);
            Assert.IsFalse(content.Contains("style=\"", StringComparison.Ordinal), $"SharedUI Razor files must use design-system classes instead of inline styles. Found inline style in {razorFile}.");
        }
    }

    [TestMethod]
    public void Repository_Source_DoesNotContain_MudBlazorReferences()
    {
        var sourceRoots = new[]
        {
            Path.Combine(RepositoryRoot, "src"),
            Path.Combine(RepositoryRoot, "tests")
        };

        var sourceFiles = sourceRoots
            .Where(Directory.Exists)
            .SelectMany(root => Directory.GetFiles(root, "*.*", SearchOption.AllDirectories))
            .Where(path =>
                (path.EndsWith(".cs", StringComparison.Ordinal)
                 || path.EndsWith(".razor", StringComparison.Ordinal)
                 || path.EndsWith(".csproj", StringComparison.Ordinal)
                 || path.EndsWith(".props", StringComparison.Ordinal))
                && !path.EndsWith("CleanArchitectureReferenceTests.cs", StringComparison.Ordinal));

        foreach (var sourceFile in sourceFiles)
        {
            var content = File.ReadAllText(sourceFile);
            Assert.IsFalse(content.Contains("MudBlazor", StringComparison.Ordinal), $"Syncfusion-only policy violation found in {sourceFile}.");
            Assert.IsFalse(content.Contains("MudBlazor.Extensions", StringComparison.Ordinal), $"Syncfusion-only policy violation found in {sourceFile}.");
        }
    }

    [TestMethod]
    public void AppHost_Project_Declares_TargetFramework()
    {
        var appHostPath = Path.Combine(RepositoryRoot, "src", "Aspire", "ServiceMarketplace.AppHost", "ServiceMarketplace.AppHost.csproj");
        var content = File.ReadAllText(appHostPath);

        StringAssert.Contains(content, "<TargetFramework>net10.0</TargetFramework>");
    }

    [TestMethod]
    public void AppHost_LaunchProfile_Exists_And_Configures_LocalAspireEndpoints()
    {
        var launchSettingsPath = Path.Combine(RepositoryRoot, "src", "Aspire", "ServiceMarketplace.AppHost", "Properties", "launchSettings.json");
        Assert.IsTrue(File.Exists(launchSettingsPath), $"AppHost launch settings were not found: {launchSettingsPath}");

        var content = File.ReadAllText(launchSettingsPath);
        StringAssert.Contains(content, "\"https\"");
        StringAssert.Contains(content, "ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL");
        StringAssert.Contains(content, "ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL");
        StringAssert.Contains(content, "ASPIRE_RESOURCE_SERVICE_ENDPOINT_URL");
    }

    [TestMethod]
    public void LegacyVisualStudioAspireDuplicates_DoNotExist()
    {
        Assert.IsFalse(Directory.Exists(Path.Combine(RepositoryRoot, "ServiceMarketplace1.AppHost")), "Legacy duplicate AppHost folder should not exist.");
        Assert.IsFalse(Directory.Exists(Path.Combine(RepositoryRoot, "ServiceMarketplace1.ServiceDefaults")), "Legacy duplicate ServiceDefaults folder should not exist.");
        Assert.IsFalse(File.Exists(Path.Combine(RepositoryRoot, "aspire.config.json")), "Root-level aspire.config.json duplicate should not exist.");
    }

    private static void AssertContainsNoForbiddenApplicationReferences(string[] references, string projectName)
    {
        foreach (var reference in references)
        {
            if (IsOtherModuleApplication(reference, projectName) || reference.EndsWith(".Infrastructure", StringComparison.Ordinal) || reference.EndsWith(".Api", StringComparison.Ordinal) || reference.StartsWith("ServiceMarketplace.Web.", StringComparison.Ordinal) || reference.StartsWith("ServiceMarketplace.Mobile.", StringComparison.Ordinal))
            {
                Assert.Fail($"{projectName} has a forbidden project reference: {reference}.");
            }
        }
    }

    private static void AssertContainsNoUiOrApiReferences(string[] references, string projectName)
    {
        foreach (var reference in references)
        {
            if (reference.EndsWith(".Api", StringComparison.Ordinal) || reference.StartsWith("ServiceMarketplace.Web.", StringComparison.Ordinal) || reference.StartsWith("ServiceMarketplace.Mobile.", StringComparison.Ordinal))
            {
                Assert.Fail($"{projectName} has a forbidden UI/API project reference: {reference}.");
            }
        }
    }

    private static void AssertProjectDoesNotReference(string relativeProjectPath, string forbiddenPattern, string message)
    {
        var references = GetProjectReferences(relativeProjectPath);
        foreach (var reference in references)
        {
            if (System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(forbiddenPattern, reference, ignoreCase: false))
            {
                Assert.Fail($"{Path.GetFileName(relativeProjectPath)} references forbidden project {reference}. {message}");
            }
        }
    }

    private static bool IsOtherModuleApplication(string reference, string projectName)
        => reference.EndsWith(".Application", StringComparison.Ordinal) && !string.Equals(reference, projectName, StringComparison.Ordinal);

    private static string[] GetProjectReferences(string relativeProjectPath)
    {
        var projectPath = Path.Combine(RepositoryRoot, relativeProjectPath.Replace('/', Path.DirectorySeparatorChar));
        Assert.IsTrue(File.Exists(projectPath), $"Project file was not found: {projectPath}");

        var document = XDocument.Load(projectPath);
        return document
            .Descendants("ProjectReference")
            .Select(element => Path.GetFileNameWithoutExtension((string?)element.Attribute("Include") ?? string.Empty))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToArray();
    }

    private sealed record ModuleRule(string ModuleName)
    {
        public string DomainProjectName => $"ServiceMarketplace.{ModuleName}.Domain";
        public string ApplicationProjectName => $"ServiceMarketplace.{ModuleName}.Application";
        public string InfrastructureProjectName => $"ServiceMarketplace.{ModuleName}.Infrastructure";
        public string DomainProjectPath => $"src/Modules/{ModuleName}/{DomainProjectName}/{DomainProjectName}.csproj";
        public string ApplicationProjectPath => $"src/Modules/{ModuleName}/{ApplicationProjectName}/{ApplicationProjectName}.csproj";
        public string InfrastructureProjectPath => $"src/Modules/{ModuleName}/{InfrastructureProjectName}/{InfrastructureProjectName}.csproj";
    }
}
