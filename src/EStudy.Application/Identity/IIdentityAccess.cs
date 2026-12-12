namespace EStudy.Application.Identity;

public interface IIdentityAccess
{
    Task<bool> LoginAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct
    );
    Task LogoutAsync(CancellationToken ct);
    Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct);
}
