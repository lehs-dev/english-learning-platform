using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Application.Identity.Accounts;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Authorization.Mutations;

internal sealed class SqlGovernanceAccountStore(StudyDbContext db)
    : IGovernanceAccountStore
{
    public Task<string?> ReadKindAsync(Guid userId, CancellationToken ct) =>
        db
            .AccountStates.AsNoTracking()
            .Where(state => state.UserId == userId)
            .Select(state => state.AccountKind)
            .SingleOrDefaultAsync(ct);

    public async Task<AccountAccessSnapshot?> FindAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var state = await db.AccountStates.SingleOrDefaultAsync(
            account => account.UserId == userId,
            ct
        );
        return state is null
            ? null
            : new(
                state.UserId,
                state.AccountKind,
                state.ActivationState,
                state.IsSuspended,
                state.Rev
            );
    }

    public async Task<bool> UserExistsAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        // Retain the original credential concurrency stamp for the staged write.
        await db.Users.SingleOrDefaultAsync(user => user.Id == userId, ct)
            is not null;

    public async Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) => await CurrentIdentityGrants.ReadGovernanceAsync(db, userId, ct);

    public async Task<Guid> StageSuspensionAsync(
        Guid actorId,
        Guid userId,
        Guid expectedRevision,
        bool suspend,
        string reason,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var state = await db.AccountStates.FindAsync([userId], ct)
            ?? throw GovernanceMutationErrors.Missing();
        var user = await db.Users.FindAsync([userId], ct)
            ?? throw GovernanceMutationErrors.Missing();
        state.ChangeSuspension(actorId, expectedRevision, suspend, reason, now);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.ConcurrencyStamp = Guid.NewGuid().ToString("D");
        return state.Rev;
    }

    public Guid AddSuspensionEvent(
        Guid actorId,
        Guid userId,
        bool suspend,
        string reason,
        Guid previousRevision,
        Guid revision,
        DateTimeOffset now
    )
    {
        var change = new AccountSuspensionEvent(
            userId,
            actorId,
            suspend,
            reason,
            previousRevision,
            revision,
            now
        );
        db.Set<AccountSuspensionEvent>().Add(change);
        return change.Id;
    }
}
