using Microsoft.Extensions.Options;
using ServiceMarketplace.Identity.Application.Abstractions;
using ServiceMarketplace.Identity.Application.Configuration;
using ServiceMarketplace.Identity.Domain;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Identity.Application.UseCases;

public sealed record ProvisionAccessAccountCommand(
    string UserId,
    string Email,
    string Password,
    IReadOnlyCollection<string> Roles);

public sealed record ProvisionAccessAccountResult(
    string UserId,
    string Email,
    string[] Roles,
    string[] Permissions,
    bool EmailVerified,
    string? EmailVerificationToken,
    DateTime? EmailVerificationExpiresUtc);

public sealed class ProvisionAccessAccountHandler(
    IAccessAccountRepository accessAccountRepository,
    IPasswordHasher passwordHasher,
    IAccessTokenFactory accessTokenFactory,
    IOptions<IdentityAccessOptions> identityAccessOptions,
    TimeProvider timeProvider)
{
    public async Task<Result<ProvisionAccessAccountResult>> HandleAsync(ProvisionAccessAccountCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
        {
            return Result<ProvisionAccessAccountResult>.Failure(new Error("identity.access_account.password_invalid", "Passwords must be at least 8 characters."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var normalizedEmail = command.Email.Trim().ToUpperInvariant();
        var roles = AccessRoleCatalog.NormalizeRoles(command.Roles);
        var permissions = AccessRoleCatalog.BuildPermissions(roles);

        var existingByUserId = await accessAccountRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var existingByEmail = await accessAccountRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);

        if (existingByEmail is not null && !string.Equals(existingByEmail.UserId, command.UserId, StringComparison.OrdinalIgnoreCase))
        {
            return Result<ProvisionAccessAccountResult>.Failure(new Error("identity.access_account.email_in_use", "An access account already exists for that email address."));
        }

        var account = existingByUserId ?? existingByEmail;
        if (account is null)
        {
            var createResult = AccessAccount.Create(command.UserId, command.Email, passwordHasher.Hash(command.Password), roles, permissions, utcNow);
            if (createResult.IsFailure)
            {
                return Result<ProvisionAccessAccountResult>.Failure(createResult.Error!);
            }

            account = createResult.Value!;
        }
        else
        {
            var mergedRoles = account.Roles.Concat(roles).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var assignRolesResult = account.AssignRoles(mergedRoles, AccessRoleCatalog.BuildPermissions(mergedRoles), utcNow);
            if (assignRolesResult.IsFailure)
            {
                return Result<ProvisionAccessAccountResult>.Failure(assignRolesResult.Error!);
            }
        }

        string? emailVerificationToken = null;
        DateTime? emailVerificationExpiresUtc = null;
        if (!account.EmailVerified)
        {
            emailVerificationToken = account.PendingEmailVerificationToken;
            emailVerificationExpiresUtc = account.PendingEmailVerificationExpiresUtc;

            if (string.IsNullOrWhiteSpace(emailVerificationToken) || !emailVerificationExpiresUtc.HasValue || emailVerificationExpiresUtc.Value <= utcNow)
            {
                emailVerificationToken = accessTokenFactory.CreateToken();
                emailVerificationExpiresUtc = utcNow.AddHours(identityAccessOptions.Value.EmailVerificationLifetimeHours);
                var verificationResult = account.RequestEmailVerification(emailVerificationToken, emailVerificationExpiresUtc.Value, utcNow);
                if (verificationResult.IsFailure)
                {
                    return Result<ProvisionAccessAccountResult>.Failure(verificationResult.Error!);
                }
            }
        }

        await accessAccountRepository.SaveAsync(account, cancellationToken);

        return Result<ProvisionAccessAccountResult>.Success(new ProvisionAccessAccountResult(
            account.UserId,
            account.Email,
            account.Roles.ToArray(),
            account.Permissions.ToArray(),
            account.EmailVerified,
            emailVerificationToken,
            emailVerificationExpiresUtc));
    }
}

public sealed record LoginCommand(string Email, string Password);

public sealed record SessionAuthenticationResult(
    string UserId,
    string Email,
    string[] Roles,
    string[] Permissions,
    bool EmailVerified,
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresUtc,
    DateTime RefreshTokenExpiresUtc);

public sealed class LoginHandler(
    IAccessAccountRepository accessAccountRepository,
    IAccessSessionRepository accessSessionRepository,
    IPasswordHasher passwordHasher,
    IAccessTokenFactory accessTokenFactory,
    IOptions<IdentityAccessOptions> identityAccessOptions,
    TimeProvider timeProvider)
{
    public async Task<Result<SessionAuthenticationResult>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password))
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.login.invalid", "Email and password are required."));
        }

        var account = await accessAccountRepository.GetByNormalizedEmailAsync(command.Email.Trim().ToUpperInvariant(), cancellationToken);
        if (account is null || !passwordHasher.Verify(command.Password, account.PasswordHash))
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.login.invalid", "The provided credentials are invalid."));
        }

        if (account.Status != AccessAccountStatus.Active)
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.login.inactive", "This account is not active."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var accessToken = accessTokenFactory.CreateToken();
        var refreshToken = accessTokenFactory.CreateToken();
        var accessTokenExpiresUtc = utcNow.AddMinutes(identityAccessOptions.Value.AccessTokenLifetimeMinutes);
        var refreshTokenExpiresUtc = utcNow.AddDays(identityAccessOptions.Value.RefreshTokenLifetimeDays);

        var sessionResult = AccessSession.Create(Guid.NewGuid().ToString("N"), account.UserId, accessToken, refreshToken, accessTokenExpiresUtc, refreshTokenExpiresUtc, utcNow);
        if (sessionResult.IsFailure)
        {
            return Result<SessionAuthenticationResult>.Failure(sessionResult.Error!);
        }

        var loginResult = account.RecordLogin(utcNow);
        if (loginResult.IsFailure)
        {
            return Result<SessionAuthenticationResult>.Failure(loginResult.Error!);
        }

        await accessSessionRepository.SaveAsync(sessionResult.Value!, cancellationToken);
        await accessAccountRepository.SaveAsync(account, cancellationToken);

        return Result<SessionAuthenticationResult>.Success(new SessionAuthenticationResult(
            account.UserId,
            account.Email,
            account.Roles.ToArray(),
            account.Permissions.ToArray(),
            account.EmailVerified,
            accessToken,
            refreshToken,
            accessTokenExpiresUtc,
            refreshTokenExpiresUtc));
    }
}

public sealed record RefreshSessionCommand(string RefreshToken);

public sealed class RefreshSessionHandler(
    IAccessAccountRepository accessAccountRepository,
    IAccessSessionRepository accessSessionRepository,
    IAccessTokenFactory accessTokenFactory,
    IOptions<IdentityAccessOptions> identityAccessOptions,
    TimeProvider timeProvider)
{
    public async Task<Result<SessionAuthenticationResult>> HandleAsync(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.refresh.refresh_token_required", "A refresh token is required."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var session = await accessSessionRepository.GetByRefreshTokenAsync(command.RefreshToken.Trim(), cancellationToken);
        if (session is null || !session.IsRefreshTokenActive(utcNow))
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.refresh.invalid", "The refresh token is invalid or expired."));
        }

        var account = await accessAccountRepository.GetByUserIdAsync(session.UserId, cancellationToken);
        if (account is null || account.Status != AccessAccountStatus.Active)
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.refresh.account_missing", "The access account could not be loaded."));
        }

        var accessToken = accessTokenFactory.CreateToken();
        var refreshToken = accessTokenFactory.CreateToken();
        var accessTokenExpiresUtc = utcNow.AddMinutes(identityAccessOptions.Value.AccessTokenLifetimeMinutes);
        var refreshTokenExpiresUtc = utcNow.AddDays(identityAccessOptions.Value.RefreshTokenLifetimeDays);

        var refreshResult = session.Refresh(accessToken, refreshToken, accessTokenExpiresUtc, refreshTokenExpiresUtc, utcNow);
        if (refreshResult.IsFailure)
        {
            return Result<SessionAuthenticationResult>.Failure(refreshResult.Error!);
        }

        await accessSessionRepository.SaveAsync(session, cancellationToken);

        return Result<SessionAuthenticationResult>.Success(new SessionAuthenticationResult(
            account.UserId,
            account.Email,
            account.Roles.ToArray(),
            account.Permissions.ToArray(),
            account.EmailVerified,
            session.AccessToken,
            session.RefreshToken,
            session.AccessTokenExpiresUtc,
            session.RefreshTokenExpiresUtc));
    }
}

public sealed record LogoutSessionCommand(string RefreshToken);

public sealed class LogoutSessionHandler(
    IAccessSessionRepository accessSessionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result> HandleAsync(LogoutSessionCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return Result.Failure(new Error("identity.logout.refresh_token_required", "A refresh token is required."));
        }

        var session = await accessSessionRepository.GetByRefreshTokenAsync(command.RefreshToken.Trim(), cancellationToken);
        if (session is null)
        {
            return Result.Success();
        }

        var revokeResult = session.Revoke(timeProvider.GetUtcNow().UtcDateTime);
        if (revokeResult.IsFailure)
        {
            return revokeResult;
        }

        await accessSessionRepository.SaveAsync(session, cancellationToken);
        return Result.Success();
    }
}

public sealed record GetCurrentAccessQuery(string AccessToken);

public sealed class GetCurrentAccessHandler(
    IAccessAccountRepository accessAccountRepository,
    IAccessSessionRepository accessSessionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<SessionAuthenticationResult>> HandleAsync(GetCurrentAccessQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.AccessToken))
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.current.access_token_required", "An access token is required."));
        }

        var session = await accessSessionRepository.GetByAccessTokenAsync(query.AccessToken.Trim(), cancellationToken);
        if (session is null || !session.IsAccessTokenActive(timeProvider.GetUtcNow().UtcDateTime))
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.current.invalid", "The access token is invalid or expired."));
        }

        var account = await accessAccountRepository.GetByUserIdAsync(session.UserId, cancellationToken);
        if (account is null)
        {
            return Result<SessionAuthenticationResult>.Failure(new Error("identity.current.account_missing", "The access account could not be loaded."));
        }

        return Result<SessionAuthenticationResult>.Success(new SessionAuthenticationResult(
            account.UserId,
            account.Email,
            account.Roles.ToArray(),
            account.Permissions.ToArray(),
            account.EmailVerified,
            session.AccessToken,
            session.RefreshToken,
            session.AccessTokenExpiresUtc,
            session.RefreshTokenExpiresUtc));
    }
}

public sealed record AssignRolesCommand(string UserId, IReadOnlyCollection<string> Roles);

public sealed class AssignRolesHandler(
    IAccessAccountRepository accessAccountRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<ProvisionAccessAccountResult>> HandleAsync(AssignRolesCommand command, CancellationToken cancellationToken)
    {
        var account = await accessAccountRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (account is null)
        {
            return Result<ProvisionAccessAccountResult>.Failure(new Error("identity.assign_roles.account_missing", "The access account could not be found."));
        }

        var roles = AccessRoleCatalog.NormalizeRoles(command.Roles);
        var assignResult = account.AssignRoles(roles, AccessRoleCatalog.BuildPermissions(roles), timeProvider.GetUtcNow().UtcDateTime);
        if (assignResult.IsFailure)
        {
            return Result<ProvisionAccessAccountResult>.Failure(assignResult.Error!);
        }

        await accessAccountRepository.SaveAsync(account, cancellationToken);
        return Result<ProvisionAccessAccountResult>.Success(new ProvisionAccessAccountResult(account.UserId, account.Email, account.Roles.ToArray(), account.Permissions.ToArray(), account.EmailVerified, account.PendingEmailVerificationToken, account.PendingEmailVerificationExpiresUtc));
    }
}

public sealed record RequestPasswordResetCommand(string Email);
public sealed record PasswordResetChallenge(string? Token, DateTime? ExpiresUtc);

public sealed class RequestPasswordResetHandler(
    IAccessAccountRepository accessAccountRepository,
    IAccessTokenFactory accessTokenFactory,
    IOptions<IdentityAccessOptions> identityAccessOptions,
    TimeProvider timeProvider)
{
    public async Task<Result<PasswordResetChallenge>> HandleAsync(RequestPasswordResetCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email))
        {
            return Result<PasswordResetChallenge>.Failure(new Error("identity.password_reset.email_required", "An email address is required."));
        }

        var account = await accessAccountRepository.GetByNormalizedEmailAsync(command.Email.Trim().ToUpperInvariant(), cancellationToken);
        if (account is null)
        {
            return Result<PasswordResetChallenge>.Success(new PasswordResetChallenge(null, null));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var token = accessTokenFactory.CreateToken();
        var expiresUtc = utcNow.AddHours(identityAccessOptions.Value.PasswordResetLifetimeHours);
        var requestResult = account.RequestPasswordReset(token, expiresUtc, utcNow);
        if (requestResult.IsFailure)
        {
            return Result<PasswordResetChallenge>.Failure(requestResult.Error!);
        }

        await accessAccountRepository.SaveAsync(account, cancellationToken);
        return Result<PasswordResetChallenge>.Success(new PasswordResetChallenge(token, expiresUtc));
    }
}

public sealed record ConfirmPasswordResetCommand(string Token, string NewPassword);

public sealed class ConfirmPasswordResetHandler(
    IAccessAccountRepository accessAccountRepository,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
{
    public async Task<Result> HandleAsync(ConfirmPasswordResetCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Token) || string.IsNullOrWhiteSpace(command.NewPassword) || command.NewPassword.Length < 8)
        {
            return Result.Failure(new Error("identity.password_reset.invalid", "A valid token and password are required."));
        }

        var account = await accessAccountRepository.GetByPasswordResetTokenAsync(command.Token.Trim(), cancellationToken);
        if (account is null || !account.PendingPasswordResetExpiresUtc.HasValue || account.PendingPasswordResetExpiresUtc.Value < timeProvider.GetUtcNow().UtcDateTime)
        {
            return Result.Failure(new Error("identity.password_reset.invalid", "The password reset token is invalid or expired."));
        }

        var changePasswordResult = account.ChangePassword(passwordHasher.Hash(command.NewPassword), timeProvider.GetUtcNow().UtcDateTime);
        if (changePasswordResult.IsFailure)
        {
            return changePasswordResult;
        }

        await accessAccountRepository.SaveAsync(account, cancellationToken);
        return Result.Success();
    }
}

public sealed record RequestEmailVerificationCommand(string UserId);
public sealed record EmailVerificationChallenge(string? Token, DateTime? ExpiresUtc);

public sealed class RequestEmailVerificationHandler(
    IAccessAccountRepository accessAccountRepository,
    IAccessTokenFactory accessTokenFactory,
    IOptions<IdentityAccessOptions> identityAccessOptions,
    TimeProvider timeProvider)
{
    public async Task<Result<EmailVerificationChallenge>> HandleAsync(RequestEmailVerificationCommand command, CancellationToken cancellationToken)
    {
        var account = await accessAccountRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (account is null)
        {
            return Result<EmailVerificationChallenge>.Failure(new Error("identity.email_verification.account_missing", "The access account could not be found."));
        }

        if (account.EmailVerified)
        {
            return Result<EmailVerificationChallenge>.Success(new EmailVerificationChallenge(null, null));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var token = account.PendingEmailVerificationToken;
        var expiresUtc = account.PendingEmailVerificationExpiresUtc;

        if (string.IsNullOrWhiteSpace(token) || !expiresUtc.HasValue || expiresUtc.Value <= utcNow)
        {
            token = accessTokenFactory.CreateToken();
            expiresUtc = utcNow.AddHours(identityAccessOptions.Value.EmailVerificationLifetimeHours);
            var requestResult = account.RequestEmailVerification(token, expiresUtc.Value, utcNow);
            if (requestResult.IsFailure)
            {
                return Result<EmailVerificationChallenge>.Failure(requestResult.Error!);
            }
            await accessAccountRepository.SaveAsync(account, cancellationToken);
        }

        return Result<EmailVerificationChallenge>.Success(new EmailVerificationChallenge(token, expiresUtc));
    }
}

public sealed record ConfirmEmailVerificationCommand(string Token);

public sealed class ConfirmEmailVerificationHandler(
    IAccessAccountRepository accessAccountRepository,
    TimeProvider timeProvider)
{
    public async Task<Result> HandleAsync(ConfirmEmailVerificationCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Token))
        {
            return Result.Failure(new Error("identity.email_verification.token_required", "An email verification token is required."));
        }

        var account = await accessAccountRepository.GetByEmailVerificationTokenAsync(command.Token.Trim(), cancellationToken);
        if (account is null || !account.PendingEmailVerificationExpiresUtc.HasValue || account.PendingEmailVerificationExpiresUtc.Value < timeProvider.GetUtcNow().UtcDateTime)
        {
            return Result.Failure(new Error("identity.email_verification.invalid", "The email verification token is invalid or expired."));
        }

        var confirmResult = account.ConfirmEmail(timeProvider.GetUtcNow().UtcDateTime);
        if (confirmResult.IsFailure)
        {
            return confirmResult;
        }

        await accessAccountRepository.SaveAsync(account, cancellationToken);
        return Result.Success();
    }
}
