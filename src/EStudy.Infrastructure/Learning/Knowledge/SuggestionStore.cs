using EStudy.Application.Learning.Knowledge;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Learning.Knowledge;

internal sealed class SuggestionStore(PlatformDbContext db) : ISuggestionStore
{
    public Task<int> MinutesAsync(Guid owner, CancellationToken ct) =>
        db
            .Database.SqlQuery<int>(
                $"SELECT CAST(MinutesPerDay AS int) AS Value FROM app.Learners WHERE UserId={owner}"
            )
            .SingleOrDefaultAsync(ct);

    public Task SkipAsync(
        Guid owner,
        long unit,
        DateOnly day,
        CancellationToken ct
    ) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT study.SkippedSuggestions VALUES({owner},{unit},{day})",
            ct
        );

    public Task<List<PracticeOption>> OptionsAsync(
        Guid owner,
        DateOnly? day,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<PracticeOption>(
                $"""
SELECT DISTINCT k.UnitId,l.LessonId,l.VersionId,l.Title,k.Mode,b.Kind,CAST(l.Minutes AS int) AS Minutes,CAST(l.Cefr AS int) AS Level,p.PrerequisiteId,h.LastPracticed
FROM catalog.BlockKnowledge k JOIN catalog.vAvailableLessons l ON l.VersionId=k.VersionId
JOIN catalog.Blocks b ON b.Id=k.BlockId
LEFT JOIN catalog.KnowledgePrerequisites p ON p.UnitId=k.UnitId
OUTER APPLY(SELECT MAX(CONVERT(date,DATEADD(hour,7,a.EndedAt))) LastPracticed FROM study.Attempts a
WHERE a.LearnerId={owner} AND a.LessonId=l.LessonId AND a.State='Completed') h
WHERE l.ClassId IS NULL AND k.Relation='Target'
AND EXISTS(SELECT 1 FROM study.KnowledgeStates s WHERE s.UnitId=k.UnitId AND s.LearnerId={owner})
AND NOT EXISTS(SELECT 1 FROM study.SkippedSuggestions x WHERE x.LearnerId={owner} AND x.StudyDate={day} AND x.UnitId=k.UnitId)
AND NOT EXISTS(SELECT 1 FROM study.Attempts a WHERE a.LearnerId={owner} AND a.State IN ('Active','Paused') AND a.Intent='Test')
"""
            )
            .ToListAsync(ct);
}
