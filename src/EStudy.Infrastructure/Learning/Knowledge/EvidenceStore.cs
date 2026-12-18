using EStudy.Application.Learning.Knowledge;
using EStudy.Domain.Learning.Knowledge;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Learning.Knowledge;

internal sealed class EvidenceStore(PlatformDbContext db) : IEvidenceStore
{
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
                SELECT s.UnitId,k.Label,s.Skill,s.Stage,s.Correct,s.Misses,s.DistinctDays,s.NextReview,s.LastSeen,s.LastOutcome
                FROM study.KnowledgeStates s JOIN catalog.KnowledgeUnits k ON k.Id=s.UnitId
                WHERE s.LearnerId={owner} ORDER BY s.NextReview,s.Misses DESC,k.Label,s.UnitId,s.Skill
                """
            )
            .ToListAsync(ct);
}
