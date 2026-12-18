using EStudy.Application.Learning.Knowledge;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Learning.Knowledge;

internal sealed class CheckStore(PlatformDbContext db) : ICheckStore
{
    public Task<long?> LastPlanAsync(Guid owner, CancellationToken ct) =>
        db
            .Database.SqlQuery<long?>(
                $"SELECT MAX(Id) AS Value FROM study.Plans WHERE LearnerId={owner} AND State='Finished'"
            )
            .SingleAsync(ct);

    public Task<CheckStats> ResultsAsync(
        Guid owner,
        long plan,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<CheckStats>(
                $"""
SELECT (SELECT COUNT(DISTINCT UnitId) FROM study.PlanOutcomes WHERE PlanId={plan}) Units,
COUNT(*) Evaluated,COUNT(CASE WHEN e.Outcome IN ('Correct','Miss') THEN 1 END) Graded,
COUNT(CASE WHEN e.Outcome='Correct' THEN 1 END) Correct,
COUNT(DISTINCT CASE WHEN e.Outcome IN ('Correct','Miss') THEN e.LessonId END) Lessons,
COUNT(DISTINCT CASE WHEN e.Outcome IN ('Correct','Miss') THEN e.UnitId END) TestedUnits,
COUNT(CASE WHEN e.Outcome='Miss' THEN 1 END) Missing
FROM study.AssessmentEvidence e WHERE e.LearnerId={owner} AND e.PlanId={plan} AND e.Latest=1
"""
            )
            .SingleAsync(ct);

    public Task<List<CheckPaper>> PapersAsync(
        Guid owner,
        long plan,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<CheckPaper>(
                $"""
                SELECT DISTINCT l.LessonId,l.VersionId,l.Title,k.Mode,CAST(l.Minutes AS int) Minutes
                FROM study.PlanOutcomes x JOIN catalog.BlockKnowledge k ON k.UnitId=x.UnitId AND k.Relation='Target'
                JOIN catalog.Blocks b ON b.Id=k.BlockId JOIN catalog.vAvailableLessons l ON l.VersionId=k.VersionId
                WHERE x.PlanId={plan} AND x.LearnerId={owner} AND l.ClassId IS NULL AND b.Kind IN ('Typing','Quiz','Translation')
                AND k.Mode NOT IN ('Shadowing','ListenSpeak','Read')
                AND NOT EXISTS (SELECT 1 FROM study.Attempts a WHERE a.LearnerId={owner} AND a.Intent='Test' AND a.State IN ('Active','Paused'))
                ORDER BY l.LessonId,k.Mode
                """
            )
            .ToListAsync(ct);
}
