namespace ServiceMarketplace.SharedKernel.Configuration;

public sealed class SecurityOptions
{
    public string AuthenticationScheme { get; set; } = "AccessToken";
    public bool AllowAnonymousFoundationEndpoint { get; set; }
}
