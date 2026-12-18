using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Identity.Profiles;

namespace EStudy.Application.Identity.V2;

public sealed class V2IdentityService(
    IV2IdentityStore store,
    IConfirmationDelivery delivery,
    IPasswordRecoveryDelivery recovery
)
{
    public async Task<AccountProfile> InviteAsync(
        AccountService accounts,
        Guid admin,
        string email,
        string handle,
        string displayName,
        string education,
        string bio,
        CancellationToken ct
    )
    {
        var address = V2IdentityValidation.Email(email);
        var secret =
            Convert.ToBase64String(
                System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)
            ) + "aZ1!";
        var profile = await accounts.RegisterAsync(
            address,
            secret,
            V2IdentityValidation.Handle(handle),
            V2IdentityValidation.DisplayName(displayName),
            ct
        );
        var application = await accounts.ApplyAsync(
            profile.UserId,
            education,
            bio,
            null,
            ct
        );
        var result = await accounts.DecideAsync(
            admin,
            profile.UserId,
            "Active",
            null,
            application.Stamp,
            ct
        );
        var link = await store.RecoveryAsync(address, ct)
            ?? throw new UseCaseException(
                409,
                "account.already_exists",
                "Check this email."
            );
        await recovery.SendResetLinkAsync(link, ct);
        return result;
    }

    public async Task ForgotAsync(string email, CancellationToken ct)
    {
        if (
            await store.RecoveryAsync(V2IdentityValidation.Email(email), ct) is
            { } link
        )
            await recovery.SendResetLinkAsync(link, ct);
    }

    public async Task ResetAsync(
        string token,
        string password,
        CancellationToken ct
    )
    {
        if (
            string.IsNullOrWhiteSpace(token)
            || token.Length > 4096
            || !await store.ResetAsync(
                token,
                V2IdentityValidation.Password(password),
                ct
            )
        )
            throw new UseCaseException(
                422,
                "auth.invalid_token",
                "Invalid or expired reset link."
            );
    }

    public async Task<V2RegistrationResult> RegisterAsync(
        string? email,
        string? password,
        string? displayName,
        string? handle,
        CancellationToken ct
    )
    {
        var result = await store.RegisterAsync(
            V2IdentityValidation.Email(email),
            V2IdentityValidation.Password(password),
            V2IdentityValidation.DisplayName(displayName),
            V2IdentityValidation.Handle(handle),
            ct
        );
        await delivery.SendAsync(result.Confirmation, ct);
        return result;
    }

    public Task<bool> ConfirmEmailAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096)
            throw new UseCaseException(
                422,
                "auth.invalid_token",
                "Token is invalid."
            );
        return ConfirmAsync(token, ct);
    }

    private async Task<bool> ConfirmAsync(string token, CancellationToken ct)
    {
        if (!await store.ConfirmEmailAsync(token, ct))
            throw new UseCaseException(
                422,
                "auth.invalid_token",
                "Token is invalid or expired."
            );
        return true;
    }

    public async Task<EmailConfirmation?> ResendAsync(
        string? email,
        CancellationToken ct
    )
    {
        var confirmation = await store.ResendAsync(
            V2IdentityValidation.Email(email),
            ct
        );
        if (confirmation is not null)
            await delivery.SendAsync(confirmation, ct);
        return confirmation;
    }

    public async Task<V2IdentitySnapshot> LoginAsync(
        string? email,
        string? password,
        bool rememberMe,
        CancellationToken ct
    )
    {
        var snapshot = await store.AuthenticateAsync(
            V2IdentityValidation.Email(email),
            V2IdentityValidation.Password(password),
            rememberMe,
            ct
        );
        if (snapshot is null)
            throw new UseCaseException(
                401,
                "auth.invalid_credentials",
                "Email or password is invalid."
            );
        if (snapshot.AccountState != "Active")
            throw new UseCaseException(
                403,
                "account.suspended",
                "Account is unavailable."
            );
        if (!snapshot.EmailVerified)
            throw new UseCaseException(
                403,
                "account.email_unverified",
                "Verify your email before signing in."
            );
        await store.SignInAsync(snapshot, rememberMe, ct);
        return snapshot;
    }

    public Task LogoutAsync(CancellationToken ct) => store.SignOutAsync(ct);

    public async Task<V2IdentitySnapshot> RequireAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var snapshot = await store.ReadAsync(userId, ct)
            ?? throw new UseCaseException(
                401,
                "session.expired",
                "Sign in again."
            );
        if (snapshot.AccountState != "Active")
            throw new UseCaseException(
                403,
                "account.suspended",
                "Account is unavailable."
            );
        return snapshot;
    }
}
