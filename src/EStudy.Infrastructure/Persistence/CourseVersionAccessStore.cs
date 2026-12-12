using EStudy.Application.Content;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseVersionAccessStore(StudyDbContext db, CoursePublicationStore publications)
    : ICourseVersionAccess, ICourseTakedownStore
{
    public Task<bool> IsBlockedAsync(Guid courseVersionId, CancellationToken ct) =>
        db.Set<CourseVersionAccessBlock>().AnyAsync(row => row.CourseVersionId == courseVersionId, ct);

    public Task<CourseVersionAccessBlock?> FindBlockAsync(Guid versionId, CancellationToken ct) =>
        db.Set<CourseVersionAccessBlock>().AsNoTracking().SingleOrDefaultAsync(row => row.CourseVersionId == versionId, ct);

    public async Task<IReadOnlyList<PublishedVersionItem>> ReadPublishedAsync(string? search, int offset, int take, CancellationToken ct)
    {
        var query = db.CourseVersions.AsNoTracking().Where(version => version.Status == PublicationStatus.Published);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(version => EF.Functions.Collate(version.Title, "Latin1_General_100_CI_AI").Contains(search));

        return await query
            .OrderByDescending(version => version.PublishedAt).ThenBy(version => version.Id)
            .Skip(offset).Take(take)
            .Select(version => new PublishedVersionItem(version.Id, version.Title, version.Number, version.Revision,
                db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == version.Id),
                db.Set<CourseVersionAccessBlock>().Where(block => block.CourseVersionId == version.Id).Select(block => (Guid?)block.Id).FirstOrDefault(),
                db.Set<PublicationWindow>().Any(window => window.CourseVersionId == version.Id && window.EndedAt == null),
                version.ArchivedAt != null))
            .ToListAsync(ct);
    }

    public void AddWithAudit(CourseVersionAccessBlock block)
    {
        db.Set<CourseVersionAccessBlock>().Add(block);
        db.Set<GovernanceAuditLog>().Add(new GovernanceAuditLog(block));
    }

    public void RemoveWithAudit(CourseVersionAccessBlock block, Guid actorId, DateTimeOffset restoredAt, string reason)
    {
        db.Set<CourseVersionAccessBlock>().Remove(block);
        db.Set<GovernanceAuditLog>().Add(new(actorId, "content.restore", "CourseVersion", block.CourseVersionId,
            restoredAt, block.Id, new { reason, hiddenBefore = true, hiddenAfter = false }));
    }

    public async Task SaveLearningChangesAsync(CancellationToken ct)
    {
        var pending = db.ChangeTracker.Entries().Where(entry => entry.State is EntityState.Added or EntityState.Modified)
            .Select(entry => entry.Entity).ToArray();
        var newSessions = db.ChangeTracker.Entries<Session>().Where(e => e.State == EntityState.Added).Select(e => e.Entity).ToArray();
        var sessions = pending.OfType<Session>().ToDictionary(session => session.Id, session => session.CourseVersionId);
        var versionIds = sessions.Values.ToHashSet();
        var requests = pending.OfType<SessionStartRequest>().Select(request => request.SessionId)
            .Where(id => !sessions.ContainsKey(id)).Distinct().ToArray();
        if (requests.Length > 0)
            versionIds.UnionWith(await db.Sessions.Where(session => requests.Contains(session.Id))
                .Select(session => session.CourseVersionId).ToListAsync(ct));
        if (versionIds.Count == 0)
        {
            await db.SaveChangesAsync(ct);
            return;
        }
        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        var courseIds = await db.CourseVersions.AsNoTracking().Where(version => versionIds.Contains(version.Id))
            .Select(version => version.CourseId).Distinct().OrderBy(id => id).ToListAsync(ct);
        foreach (var courseId in courseIds)
            await publications.AcquireAsync(courseId, PublicationLock.Shared, ct);
        if (await db.Set<CourseVersionAccessBlock>().AnyAsync(block => versionIds.Contains(block.CourseVersionId), ct))
            throw CourseVersionAccess.Denied();
        if (newSessions.Length > 0)
        {
            await ScoringPolicyLock.AcquireAsync(db, false, ct);
            var activeId = await db.Set<ScoringPolicyVersion>().Where(p => p.Status == ScoringPolicyStatus.Active).Select(p => p.Id).SingleAsync(ct);
            if (newSessions.Any(s => s.ScorePolicyId != activeId))
                throw new EStudy.Application.Common.UseCaseException(409, "learning.scoring_policy_changed", "Scoring policy changed. Retry session start.");
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null)
            await transaction.CommitAsync(ct);
    }
}
