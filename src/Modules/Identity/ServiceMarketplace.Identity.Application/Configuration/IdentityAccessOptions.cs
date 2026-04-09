using System.ComponentModel.DataAnnotations;

namespace ServiceMarketplace.Identity.Application.Configuration;

public sealed class IdentityAccessOptions
{
    [Range(5, 1440)]
    public int AccessTokenLifetimeMinutes { get; set; } = 60;

    [Range(1, 90)]
    public int RefreshTokenLifetimeDays { get; set; } = 30;

    [Range(1, 168)]
    public int EmailVerificationLifetimeHours { get; set; } = 48;

    [Range(1, 24)]
    public int PasswordResetLifetimeHours { get; set; } = 2;

    [MinLength(12)]
    public string AdminBootstrapSecret { get; set; } = "stage03-local-admin-secret";
}
