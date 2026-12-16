using EStudy.Application.Analytics.Administration;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Administration;

internal sealed class AdminAuditReader(StudyDbContext db) : IAdminAuditReader
{
    public async Task<AdminAuditPage> ReadAsync(
        AdminAuditFilter filter,
        CancellationToken ct
    )
    {
        var query = db.Set<GovernanceAuditLog>().AsNoTracking();
        if (filter.ActionPrefix is { } prefix)
            query = query.Where(row => row.Action.StartsWith(prefix));
        if (filter.TargetId is { } target)
            query = query.Where(row => row.TargetId == target);
        if (filter.From is { } from)
            query = query.Where(row =>
                row.OccurredAt >= from && row.OccurredAt < filter.Until
            );
        // Keep the allowlist in the SQL projection so excluded details never leave the database.
        var audits = await query
            .OrderByDescending(row => row.OccurredAt)
            .ThenBy(row => row.Id)
            .Skip(filter.Offset)
            .Take(AdminAuditFilter.PageSize + 1)
            .Select(row => new AdminAuditEntry(
                row.Id,
                row.ActorId,
                row.TargetId,
                row.TargetType,
                row.Action,
                row.OccurredAt,
                row.Outcome,
                row.Action.StartsWith("academic.")
                || row.Action.StartsWith("discussions.")
                || row.Action.StartsWith("teachers.application.")
                || row.Action.StartsWith("teachers.profile.")
                || row.Action == "teachers.activation.reissue"
                || row.Action.StartsWith("content.")
                    ? row.SafeDetails
                    : null
            ))
            .ToArrayAsync(ct);
        return new AdminAuditPage(
            filter.Page,
            audits.Length > AdminAuditFilter.PageSize,
            audits.Take(AdminAuditFilter.PageSize)
        );
    }
}
