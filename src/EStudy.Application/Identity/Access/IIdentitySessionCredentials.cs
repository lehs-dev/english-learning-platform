namespace EStudy.Application.Identity.Access;

public interface IIdentitySessionCredentials
{
    Task<IdentityCredentialSnapshot?> LoadByEmailAsync(
        string email,
        CancellationToken ct
    );
    Task<IdentityCredentialSnapshot?> ReadAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<bool> IsLockedOutAsync(Guid userId, CancellationToken ct);
    Task<bool> PasswordSignInAsync(
        Guid userId,
        string password,
        bool rememberMe,
        CancellationToken ct
    );
    Task SignOutAsync(CancellationToken ct);
}
