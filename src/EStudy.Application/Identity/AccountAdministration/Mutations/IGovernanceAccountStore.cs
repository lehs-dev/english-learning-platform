using EStudy.Application.Identity.Accounts;

namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public interface IGovernanceAccountStore
{
    Task<string?> ReadKindAsync(Guid userId, CancellationToken ct);
    Task<AccountAccessSnapshot?> FindAsync(Guid userId, CancellationToken ct);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<Guid> StageSuspensionAsync(
        Guid actorId,
        Guid userId,
        Guid expectedRevision,
        bool suspend,
        string reason,
        DateTimeOffset now,
        CancellationToken ct
    );
    Guid AddSuspensionEvent(
        Guid actorId,
        Guid userId,
        bool suspend,
        string reason,
        Guid previousRevision,
        Guid revision,
        DateTimeOffset now
    );
}
