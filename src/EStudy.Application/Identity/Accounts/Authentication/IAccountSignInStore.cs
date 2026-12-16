namespace EStudy.Application.Identity.Accounts.Authentication;

public interface IAccountSignInStore
{
    Task<Guid?> FindByEmailAsync(string email, CancellationToken ct);
    Task<Guid?> FindByNameAsync(string userName, CancellationToken ct);
    Task<Guid?> FindByIdAsync(Guid accountId, CancellationToken ct);
    Task<AccountAccessSnapshot?> ReadAccessAsync(
        Guid accountId,
        CancellationToken ct
    );
    Task<bool> PasswordSignInAsync(
        Guid accountId,
        string password,
        bool persistent,
        CancellationToken ct
    );
}
