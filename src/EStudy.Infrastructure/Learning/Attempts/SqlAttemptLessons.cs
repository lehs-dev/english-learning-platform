using System.Text.Json;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Catalog;
using EStudy.Domain.Learning.Attempts;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Learning.Attempts;

internal sealed class SqlAttemptLessons(PlatformDbContext db) : IAttemptLessons
{
    public Task<long?> ClassIdAsync(long lessonId, CancellationToken ct) =>
        db.Set<Lesson>()
            .Where(l => l.Id == lessonId)
            .Select(l => l.ClassId)
            .SingleOrDefaultAsync(ct);

    public Task<AttemptAccess?> AccessAsync(
        Guid learnerId,
        long lessonId,
        long? versionId,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<AttemptAccess>(
                $"""
                SELECT v.Id AS VersionId, v.State AS VersionState, l.ClassId, c.EffectiveState AS ClassState,
                    CAST(CASE WHEN u.UserId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS ActiveLearner,
                    CAST(CASE WHEN l.Visibility='Active' THEN 1 ELSE 0 END AS bit) AS Visible,
                    CAST(CASE WHEN e.State='Active' THEN 1 ELSE 0 END AS bit) AS Enrolled,
                    CAST(CASE WHEN EXISTS (
                        SELECT 1 FROM catalog.vPublishIssues AS x WITH (HOLDLOCK) WHERE x.VersionId=v.Id
                    ) THEN 1 ELSE 0 END AS bit) AS HasIssues,
                    CAST(CASE WHEN EXISTS (
                        SELECT 1 FROM catalog.vAvailableLessons AS prior
                        WHERE prior.ClassId=l.ClassId AND prior.SortNo<l.SortNo
                          AND NOT EXISTS (SELECT 1 FROM study.Attempts AS a
                              WHERE a.LearnerId={learnerId} AND a.LessonId=prior.LessonId
                                AND a.RetryOfId IS NULL AND a.State='Completed')
                    ) THEN 1 ELSE 0 END AS bit) AS PreviousIncomplete
                FROM catalog.Lessons AS l WITH (HOLDLOCK)
                JOIN catalog.LessonVersions AS v WITH (HOLDLOCK) ON v.LessonId=l.Id
                LEFT JOIN classroom.vClassState AS c WITH (HOLDLOCK) ON c.ClassId=l.ClassId
                LEFT JOIN classroom.Enrollments AS e WITH (HOLDLOCK) ON e.ClassId=l.ClassId AND e.LearnerId={learnerId}
                LEFT JOIN app.vActiveLearners AS u WITH (HOLDLOCK) ON u.UserId={learnerId}
                WHERE l.Id={lessonId} AND (v.Id={versionId} OR ({versionId} IS NULL AND v.State='Live'))
                """
            )
            .SingleOrDefaultAsync(ct);

    public async Task<AttemptMaterial> MaterialAsync(
        long versionId,
        CancellationToken ct
    )
    {
        var header = await (
            from version in db.Set<LessonVersion>()
            join lesson in db.Set<Lesson>() on version.LessonId equals lesson.Id
            where version.Id == versionId
            select new
            {
                version.LessonId,
                lesson.Module,
                lesson.ClassId,
                version.State,
                version.CompletionRule,
                version.Title,
            }
        ).SingleAsync(ct);
        var blocks = await (
            from block in db.Set<LessonBlock>().AsNoTracking()
            join asset in db.Set<Asset>()
                on block.AssetId equals asset.Id
                into assets
            from media in assets.DefaultIfEmpty()
            where block.VersionId == versionId
            orderby block.SortNo
            select new
            {
                Block = block,
                EndMs = block.EndMs ?? media.DurationMs,
            }
        ).ToListAsync(ct);
        var options = await (
            from option in db.Set<Choice>().AsNoTracking()
            join block in db.Set<LessonBlock>()
                on option.BlockId equals block.Id
            where block.VersionId == versionId
            orderby option.ChoiceNo
            select option
        ).ToListAsync(ct);
        var byBlock = options.ToLookup(
            c => c.BlockId,
            c => new AttemptOption(c.ChoiceNo, c.Label, c.IsCorrect)
        );
        var material = blocks
            .Select(row =>
            {
                var b = row.Block;
                return new AttemptBlock(
                    b.Id,
                    b.VersionId,
                    b.SortNo,
                    b.Kind,
                    b.Required,
                    b.TextEn,
                    b.TextVi,
                    b.Hint,
                    b.Explanation,
                    b.AssetId,
                    b.SenseId,
                    b.SoundId,
                    b.StartMs,
                    row.EndMs,
                    byBlock[b.Id].ToArray(),
                    b.AcceptedJson is null
                        ? null
                        : JsonSerializer.Deserialize<string[]>(b.AcceptedJson)
                );
            })
            .ToArray();
        return new AttemptMaterial(
            header.LessonId,
            versionId,
            header.Module,
            header.ClassId,
            header.State,
            header.CompletionRule,
            header.Title,
            material
        );
    }
}
