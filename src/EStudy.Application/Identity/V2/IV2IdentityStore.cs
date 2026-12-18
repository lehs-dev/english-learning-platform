using EStudy.Application.Identity;

namespace EStudy.Application.Identity.V2;

public interface IV2IdentityStore
{
    Task<V2RegistrationResult> RegisterAsync(
        string email,
        string password,
        string displayName,
        string handle,
        CancellationToken ct
    );

    Task<PasswordResetLink?> RecoveryAsync(string email, CancellationToken ct);
    Task<bool> ResetAsync(string token, string password, CancellationToken ct);
    Task<bool> ConfirmEmailAsync(string token, CancellationToken ct);

    Task<EmailConfirmation?> ResendAsync(string email, CancellationToken ct);

    Task<V2IdentitySnapshot?> AuthenticateAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct
    );

    Task<V2IdentitySnapshot?> ReadAsync(Guid userId, CancellationToken ct);

    Task SignInAsync(
        V2IdentitySnapshot snapshot,
        bool rememberMe,
        CancellationToken ct
    );

    Task SignOutAsync(CancellationToken ct);

    Task<bool> IsCurrentAsync(
        Guid userId,
        string securityStamp,
        CancellationToken ct
    );
}
