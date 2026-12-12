using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class StudyUnitOfWork(
    StudyDbContext db,
    CoursePublicationStore publications
) : IUnitOfWork
{
    public async Task CommitAsync(CancellationToken ct)
    {
        try
        {
            await SaveLearningChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            var conflict = MapConflict(ex);
            // Untrack the failed attempt so a same-request retry only writes its new changes.
            db.ChangeTracker.Clear();
            if (conflict is not null)
                throw conflict;
            throw;
        }
    }

    private static UseCaseException? MapConflict(DbUpdateException ex)
    {
        var concurrent = ex is DbUpdateConcurrencyException;
        if (
            concurrent && ex.Entries.Any(entry => entry.Entity is Session)
            || IsUniqueViolation(ex, "PK_SessionCompletions")
            || IsUniqueViolation(ex, "UX_SessionActivities_AcknowledgmentKey")
            || IsUniqueViolation(ex, "PK_SessionAssistance")
            || IsUniqueViolation(ex, "UX_SessionAssistance_RequestKey")
        )
            return new(
                409,
                "learning.session_concurrent_update",
                "Refresh the session and retry."
            );
        if (
            concurrent
                && ex.Entries.Any(entry => entry.Entity is LearningProfile)
            || IsUniqueViolation(ex, "PK_LearningProfiles")
        )
            return new(
                409,
                "profile.concurrent_update",
                "Reload profile before saving."
            );
        if (
            concurrent
            || IsUniqueViolation(ex, "IX_ReviewRequests_CourseVersionId")
            || IsUniqueViolation(ex, "IX_ReviewRequests_CourseVersionId_Round")
            || IsUniqueViolation(ex, "IX_CourseVersions_CourseId_Number")
        )
            return new(
                409,
                "content.concurrent_update",
                "Refresh the course and retry."
            );
        if (IsUniqueViolation(ex, "IX_Enrollments_UserId_CourseVersionId"))
            return new(409, "learning.enrollment_exists", "Already enrolled.");
        if (IsUniqueViolation(ex, "IX_Sessions_EnrollmentId_LessonId"))
            return new(
                409,
                "learning.session_exists",
                "A session is already open for this lesson."
            );
        if (
            IsUniqueViolation(ex, "UX_AnswerSubmissions_Session_Key")
            || IsUniqueViolation(
                ex,
                "UX_AnswerSubmissions_Session_Exercise_Attempt"
            )
        )
            return new(
                409,
                "learning.answer_concurrent_update",
                "An answer was accepted concurrently."
            );
        if (
            IsUniqueViolation(ex, "IX_Sessions_EnrollmentId_StartRequestKey")
            || IsUniqueViolation(
                ex,
                "IX_SessionStartRequests_EnrollmentId_RequestKey"
            )
        )
            return new(
                409,
                "learning.request_key_conflict",
                "The same request key was used concurrently."
            );
        return null;
    }

    private static bool IsUniqueViolation(
        DbUpdateException ex,
        string indexName
    ) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 } sql
        && sql.Message.Contains(indexName, StringComparison.Ordinal);

    private async Task SaveLearningChangesAsync(CancellationToken ct)
    {
        var pending = db
            .ChangeTracker.Entries()
            .Where(entry =>
                entry.State is EntityState.Added or EntityState.Modified
            )
            .Select(entry => entry.Entity)
            .ToArray();
        var newSessions = db
            .ChangeTracker.Entries<Session>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity)
            .ToArray();
        var sessions = pending
            .OfType<Session>()
            .ToDictionary(
                session => session.Id,
                session => session.CourseVersionId
            );
        var versionIds = sessions.Values.ToHashSet();
        var requests = pending
            .OfType<SessionStartRequest>()
            .Select(request => request.SessionId)
            .Where(id => !sessions.ContainsKey(id))
            .Distinct()
            .ToArray();
        if (requests.Length > 0)
            versionIds.UnionWith(
                await db
                    .Sessions.Where(session => requests.Contains(session.Id))
                    .Select(session => session.CourseVersionId)
                    .ToListAsync(ct)
            );
        if (versionIds.Count == 0)
        {
            await db.SaveChangesAsync(ct);
            return;
        }
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        var courseIds = await db
            .CourseVersions.AsNoTracking()
            .Where(version => versionIds.Contains(version.Id))
            .Select(version => version.CourseId)
            .Distinct()
            .OrderBy(id => id)
            .ToListAsync(ct);
        foreach (var courseId in courseIds)
            await publications.AcquireAsync(
                courseId,
                PublicationLock.Shared,
                ct
            );
        if (
            await db.Set<CourseVersionAccessBlock>()
                .AnyAsync(
                    block => versionIds.Contains(block.CourseVersionId),
                    ct
                )
        )
            throw CourseVersionAccess.Denied();
        if (newSessions.Length > 0)
        {
            await ScoringPolicyLock.AcquireAsync(db, false, ct);
            var activeId = await db.Set<ScoringPolicyVersion>()
                .Where(p => p.Status == ScoringPolicyStatus.Active)
                .Select(p => p.Id)
                .SingleAsync(ct);
            if (newSessions.Any(s => s.ScorePolicyId != activeId))
                throw new UseCaseException(
                    409,
                    "learning.scoring_policy_changed",
                    "Scoring policy changed. Retry session start."
                );
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null)
            await transaction.CommitAsync(ct);
    }
}
