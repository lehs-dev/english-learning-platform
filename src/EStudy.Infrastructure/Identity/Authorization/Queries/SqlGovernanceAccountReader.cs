using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Queries;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Authorization.Queries;

internal sealed class SqlGovernanceAccountReader(StudyDbContext db)
    : IGovernanceAccountReader
{
    public async Task<GovernanceAccountView?> FindAsync(
        Guid userId,
        AccountGovernanceReadScope scope,
        CancellationToken ct
    )
    {
        var row = await AccountGovernanceQueryScope
            .Apply(db, scope)
            .SingleOrDefaultAsync(account => account.UserId == userId, ct);
        return row is null ? null : (await ViewsAsync([row], ct))[0];
    }

    public async Task<GovernanceReadResult<GovernanceAccountView>> ReadAsync(
        AccountGovernanceReadScope scope,
        int offset,
        int size,
        CancellationToken ct
    )
    {
        var rows = await AccountGovernanceQueryScope
            .Apply(db, scope)
            .OrderBy(account => account.UserId)
            .Skip(offset)
            .Take(size + 1)
            .ToArrayAsync(ct);
        return new(
            await ViewsAsync(rows.Take(size).ToArray(), ct),
            rows.Length > size
        );
    }

    private async Task<GovernanceAccountView[]> ViewsAsync(
        AccountState[] rows,
        CancellationToken ct
    )
    {
        var ids = rows.Select(account => account.UserId).ToArray();
        var epochs = await db.Set<AccountGovernanceState>()
            .AsNoTracking()
            .Where(state => ids.Contains(state.UserId))
            .ToListAsync(ct);
        var memberships = await db
            .UserRoles.AsNoTracking()
            .Where(membership => ids.Contains(membership.UserId))
            .ToListAsync(ct);
        return rows.Select(account => new GovernanceAccountView(
                account.UserId,
                account.AccountKind,
                account.ActivationState,
                account.IsSuspended,
                account.Rev,
                epochs
                    .SingleOrDefault(state => state.UserId == account.UserId)
                    ?.AuthorizationEpoch
                    ?? 0,
                memberships
                    .Where(membership => membership.UserId == account.UserId)
                    .Select(membership => membership.RoleId)
                    .ToArray()
            ))
            .ToArray();
    }
}
