using EStudy.Application.Learning.Knowledge;
using EStudy.Domain.Learning.Knowledge;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Learning.Knowledge;

internal sealed class EvidenceStore(PlatformDbContext db) : IEvidenceStore
{
    public Task<long?> OpenTestAsync(Guid owner, CancellationToken ct) =>
        db
            .Database.SqlQuery<long?>(
                $"SELECT MAX(Id) AS Value FROM study.Attempts WHERE LearnerId={owner} AND ClassId IS NULL AND Intent='Test' AND State IN ('Active','Paused')"
            )
            .SingleAsync(ct);

    public Task<List<ResultEntry>> DetailsAsync(
        Guid owner,
        long unit,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<ResultEntry>(
                $"""
                    SELECT TOP(12) e.StudyDate,e.Skill,e.Outcome,COALESCE(v.Title,N'Ôn thẻ cá nhân') Title,COALESCE(a.Mode,'Review') Mode
                    FROM study.KnowledgeEvidence e LEFT JOIN study.Attempts a ON a.Id=e.AttemptId
                    LEFT JOIN catalog.LessonVersions v ON v.Id=e.VersionId
                    WHERE e.LearnerId={owner} AND e.UnitId={unit} AND (e.ReviewId IS NOT NULL OR a.State='Completed' AND a.ClassId IS NULL)
                    AND NOT EXISTS(SELECT 1 FROM study.Attempts ongoing WHERE ongoing.LearnerId={owner} AND ongoing.State IN ('Active','Paused') AND ongoing.Intent='Test')
                    ORDER BY e.Id DESC
                """
            )
            .ToListAsync(ct);

    public Task<long?> ReviewUnitAsync(long review, CancellationToken ct) =>
        db
            .Database.SqlQuery<long?>(
                $"""
                SELECT u.Id AS Value FROM study.Reviews r JOIN study.Cards c ON c.Id=r.CardId
                JOIN catalog.KnowledgeUnits u ON u.SenseId=c.SenseId JOIN lex.Senses s ON s.Id=u.SenseId
                WHERE r.Id={review} AND NOT EXISTS(SELECT 1 FROM lex.Senses sibling WHERE sibling.EntryId=s.EntryId AND sibling.Id<>s.Id)
                """
            )
            .SingleOrDefaultAsync(ct);

    public async Task AppendAsync(
        Guid owner,
        long unit,
        string skill,
        string outcome,
        DateTime utc,
        DateOnly date,
        long? attempt,
        long? version,
        long? block,
        long? review,
        CancellationToken ct
    )
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT study.KnowledgeEvidence(LearnerId,UnitId,Skill,Outcome,OccurredAt,StudyDate,AttemptId,VersionId,BlockId,ReviewId)
            SELECT {owner},{unit},{skill},{outcome},{utc},{date},{attempt},{version},{block},{review}
            WHERE {review} IS NULL OR EXISTS (SELECT 1 FROM study.Reviews r JOIN study.Cards c ON c.Id=r.CardId WHERE r.Id={review} AND c.LearnerId={owner})
            """,
            ct
        );
    }

    public Task<List<KnowledgeFact>> HistoryAsync(
        Guid owner,
        long unit,
        string skill,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<KnowledgeFact>(
                $"""
                SELECT e.Outcome,e.StudyDate,a.LessonId FROM study.KnowledgeEvidence e LEFT JOIN study.Attempts a ON a.Id=e.AttemptId
                WHERE e.LearnerId={owner} AND e.UnitId={unit} AND e.Skill={skill} ORDER BY e.Id
                """
            )
            .ToListAsync(ct);

    public async Task StoreAsync(
        Guid owner,
        long unit,
        string skill,
        KnowledgeProgress p,
        CancellationToken ct
    )
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE study.KnowledgeStates SET Stage={p.Stage},Correct={p.Correct},Misses={p.Misses},DistinctDays={p.DistinctDays},NextReview={p.NextReview},LastSeen={p.LastSeen},LastOutcome={p.LastOutcome}
            WHERE LearnerId={owner} AND UnitId={unit} AND Skill={skill};
            IF @@ROWCOUNT=0 INSERT study.KnowledgeStates(LearnerId,UnitId,Skill,Stage,Correct,Misses,DistinctDays,NextReview,LastSeen,LastOutcome)
            VALUES({owner},{unit},{skill},{p.Stage},{p.Correct},{p.Misses},{p.DistinctDays},{p.NextReview},{p.LastSeen},{p.LastOutcome});
            """,
            ct
        );
    }

    public Task<List<KnowledgeSummary>> SummariesAsync(
        Guid owner,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<KnowledgeSummary>(
                $"""
                SELECT s.UnitId,k.Label,s.Skill,s.Stage,s.Correct,s.Misses,s.DistinctDays,COALESCE(cards.Due,s.NextReview) AS NextReview,s.LastSeen,s.LastOutcome
                FROM study.KnowledgeStates s JOIN catalog.KnowledgeUnits k ON k.Id=s.UnitId
                OUTER APPLY (SELECT MIN(CONVERT(date,DATEADD(hour,7,c.DueAt))) Due
                FROM study.Cards c JOIN study.DeckCards d ON d.CardId=c.Id
                WHERE c.LearnerId=s.LearnerId AND c.SenseId=k.SenseId AND c.IsPaused=0 AND s.Skill='Review') cards
                WHERE s.LearnerId={owner} AND (s.Skill<>'Review' OR cards.Due IS NOT NULL) ORDER BY NextReview,s.Misses DESC,k.Label,s.UnitId,s.Skill
                """
            )
            .ToListAsync(ct);
}
