namespace ServiceMarketplace.Contracts.Identity;

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record RefreshSessionRequest(
    string RefreshToken);

public sealed record LogoutRequest(
    string RefreshToken);

public sealed record AssignRolesRequest(
    string UserId,
    string[] Roles);

public sealed record RequestPasswordResetRequest(
    string Email);

public sealed record ConfirmPasswordResetRequest(
    string Token,
    string NewPassword);

public sealed record RequestEmailVerificationRequest(
    string UserId);

public sealed record ConfirmEmailVerificationRequest(
    string Token);

public sealed record AccessUserResponse(
    string UserId,
    string Email,
    string[] Roles,
    string[] Permissions,
    bool EmailVerified);

public sealed record AccessSessionResponse(
    AccessUserResponse User,
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresUtc,
    DateTime RefreshTokenExpiresUtc);

public sealed record PasswordResetChallengeResponse(
    bool Requested,
    string? Token,
    DateTime? ExpiresUtc);

public sealed record EmailVerificationChallengeResponse(
    bool Requested,
    string? Token,
    DateTime? ExpiresUtc);
