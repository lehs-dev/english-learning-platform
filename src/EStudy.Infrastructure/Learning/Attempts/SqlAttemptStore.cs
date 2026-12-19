using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Learning.Attempts;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Learning.Attempts;

internal sealed class SqlAttemptStore(PlatformDbContext db) : IAttemptStore
{
    public async Task<IReadOnlyList<LessonProgress>> ProgressAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var rows = await db
            .Database.SqlQuery<LessonProgress>(
                $"""
                SELECT CAST(NULL AS bigint) AS EnrollmentId,p.LessonId,p.ProgressState,p.FirstCompletedAt,p.OpenAttemptId,p.BestScore,p.LastActivityAt,lastAttempt.Module,lastAttempt.Id LastAttemptId
                FROM study.vLessonProgress p
                CROSS APPLY (SELECT TOP 1 Id,Module FROM study.Attempts a JOIN study.vAccessibleAttempts x ON x.AttemptId=a.Id WHERE a.LearnerId=p.LearnerId AND a.LessonId=p.LessonId ORDER BY a.UpdatedAt DESC,a.Id DESC) lastAttempt
                WHERE p.LearnerId={learner}
                  AND EXISTS (SELECT 1 FROM study.Attempts a JOIN study.vAccessibleAttempts x WITH (HOLDLOCK) ON x.AttemptId=a.Id
                    WHERE a.LearnerId=p.LearnerId AND a.LessonId=p.LessonId)
                ORDER BY p.LastActivityAt DESC,p.LessonId
                """
            )
            .ToListAsync(ct);
        return rows.Select(row =>
                row with
                {
                    FirstCompletedAt = row.FirstCompletedAt is { } at
                        ? DateTime.SpecifyKind(at, DateTimeKind.Utc)
                        : null,
                    LastActivityAt = DateTime.SpecifyKind(
                        row.LastActivityAt,
                        DateTimeKind.Utc
                    ),
                }
            )
            .ToList();
    }

    public Task<LearningAttempt?> FindAsync(
        Guid learnerId,
        long attemptId,
        CancellationToken ct
    ) =>
        db.Set<LearningAttempt>()
            .SingleOrDefaultAsync(
                a => a.Id == attemptId && a.LearnerId == learnerId,
                ct
            );

    public Task<LearningAttempt?> OpenAsync(
        Guid learnerId,
        long lessonId,
        CancellationToken ct
    ) =>
        db.Set<LearningAttempt>()
            .SingleOrDefaultAsync(
                a =>
                    a.LearnerId == learnerId
                    && a.LessonId == lessonId
                    && a.EndedAt == null,
                ct
            );

    public Task<string?> CompletionReceiptAsync(
        Guid learnerId,
        long attemptId,
        CancellationToken ct
    ) =>
        db.Set<AttemptAction>()
            .Where(x =>
                x.LearnerId == learnerId
                && x.AttemptId == attemptId
                && x.Kind == "Complete"
            )
            .OrderBy(x => x.Id)
            .Select(x => x.ResponseJson)
            .FirstOrDefaultAsync(ct);

    public Task<AttemptAction?> ReceiptAsync(
        Guid learnerId,
        string requestKey,
        CancellationToken ct
    ) =>
        db.Set<AttemptAction>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                a => a.LearnerId == learnerId && a.RequestKey == requestKey,
                ct
            );

    public async Task<IReadOnlyList<BlockResult>> ResultsAsync(
        long attemptId,
        CancellationToken ct
    ) =>
        await db.Set<BlockResult>()
            .Where(r => r.AttemptId == attemptId)
            .ToListAsync(ct);

    // Updating a child result must advance the attempt stamp even within a single millisecond.
    public void Touch(LearningAttempt attempt) =>
        db.Entry(attempt).Property(a => a.UpdatedAt).IsModified = true;

    public void Add(LearningAttempt attempt) => db.Add(attempt);

    public void Add(BlockResult result) => db.Add(result);

    public void Add(AttemptAction action) => db.Add(action);
}
