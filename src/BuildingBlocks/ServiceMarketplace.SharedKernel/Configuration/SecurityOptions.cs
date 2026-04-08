namespace ServiceMarketplace.SharedKernel.Configuration;

public sealed class SecurityOptions
{
    public string AuthenticationScheme { get; set; } = "DevelopmentHeader";
    public bool AllowAnonymousFoundationEndpoint { get; set; }
}
