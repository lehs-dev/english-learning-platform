using EStudy.Application.SelfStudy;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.SelfStudy.Persistence;

internal sealed class SqlStudySessionStore(StudyDbContext db)
    : IStudySessionStore
{
    public async Task<SelfStudySession?> FindOwnedAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    )
    {
        var row = await db.Set<SelfStudySessionRow>()
            .SingleOrDefaultAsync(
                row => row.Id == sessionId && row.LearnerId == learnerId,
                ct
            );
        return row is null ? null : Decode<SelfStudySession>(row.Payload);
    }

    public async Task<SelfStudySession?> FindInProgressAsync(
        Guid learnerId,
        string activityId,
        string mode,
        string intent,
        CancellationToken ct
    )
    {
        var row = await db.Set<SelfStudySessionRow>()
            .FromSqlInterpolated(
                $"""
                SELECT * FROM [academic].[Sessions] WHERE [LearnerId] = {learnerId}
                    AND JSON_VALUE([Payload], '$.status') = N'InProgress'
                    AND JSON_VALUE([Payload], '$.activity.id') COLLATE Latin1_General_100_BIN2 = {activityId}
                    AND JSON_VALUE([Payload], '$.activity.mode') COLLATE Latin1_General_100_BIN2 = {mode}
                    AND JSON_VALUE([Payload], '$.intent') = {intent}
                """
            )
            .AsNoTracking()
            .OrderByDescending(row => row.UpdatedAt)
            .ThenBy(row => row.Id)
            .FirstOrDefaultAsync(ct);
        return row is null ? null : Decode<SelfStudySession>(row.Payload);
    }

    public async Task InsertAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        db.Set<SelfStudySessionRow>()
            .Add(
                new()
                {
                    Id = session.Id,
                    LearnerId = learnerId,
                    UpdatedAt = now,
                    Payload = Encode(session),
                }
            );
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var row = db.Set<SelfStudySessionRow>()
            .Local.SingleOrDefault(row =>
                row.Id == session.Id && row.LearnerId == learnerId
            )
            ?? await db.Set<SelfStudySessionRow>()
                .SingleOrDefaultAsync(
                    row => row.Id == session.Id && row.LearnerId == learnerId,
                    ct
                )
            ?? throw SelfStudyErrors.Missing();
        row.Payload = Encode(session);
        row.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
    }
}
