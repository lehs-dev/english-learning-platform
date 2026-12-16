namespace EStudy.Application.Identity.Accounts.Profiles;

public interface IAccountProfileStore
{
    Task<AccountProfileResponse?> FindAsync(
        Guid accountId,
        CancellationToken ct
    );
    Task<bool> RenameAsync(
        Guid accountId,
        string displayName,
        DateTimeOffset now,
        CancellationToken ct
    );
}
