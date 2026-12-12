using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Queries;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Authorization.Queries;

internal sealed class SqlGovernanceAuditReader(StudyDbContext db)
    : IGovernanceAuditReader
{
    public async Task<GovernanceReadResult<GovernanceAuditView>> ReadAsync(
        AccountGovernanceReadScope scope,
        int offset,
        int size,
        CancellationToken ct
    )
    {
        var ids = AccountGovernanceQueryScope
            .Apply(db, scope)
            .Select(account => account.UserId);
        var rows = await db.Set<GovernanceAuditLog>()
            .AsNoTracking()
            .Where(entry =>
                scope.IncludeAdministrators && entry.TargetType == "Role"
                || entry.TargetType == "Account"
                    && entry.TargetId.HasValue
                    && ids.Contains(entry.TargetId.Value)
            )
            .OrderByDescending(entry => entry.OccurredAt)
            .ThenBy(entry => entry.Id)
            .Skip(offset)
            .Take(size + 1)
            .Select(entry => new GovernanceAuditView(
                entry.Id,
                entry.Action,
                entry.TargetType,
                entry.TargetId,
                entry.ActorId,
                entry.OccurredAt,
                entry.Outcome
            ))
            .ToArrayAsync(ct);
        return new(rows.Take(size).ToArray(), rows.Length > size);
    }
}
