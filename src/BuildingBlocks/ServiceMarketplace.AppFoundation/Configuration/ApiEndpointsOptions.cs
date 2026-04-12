using System.ComponentModel.DataAnnotations;

namespace ServiceMarketplace.AppFoundation.Configuration;

public sealed class ApiEndpointsOptions
{
    [Required]
    public string IdentityBaseUrl { get; set; } = "http://localhost:5268";

    [Required]
    public string PartiesBaseUrl { get; set; } = "http://localhost:5013";

    [Required]
    public string MarketplaceBaseUrl { get; set; } = "http://localhost:5198";

    [Required]
    public string MessagingBaseUrl { get; set; } = "http://localhost:5215";
}
