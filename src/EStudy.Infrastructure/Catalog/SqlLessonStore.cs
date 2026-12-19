using EStudy.Application.Catalog;
using EStudy.Domain.Catalog;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Catalog;

internal sealed class SqlLessonStore(PlatformDbContext db) : ILessonStore
{
    public async Task<int> LastPositionAsync(
        long classId,
        CancellationToken ct
    ) =>
        await db.Set<Lesson>()
            .Where(l => l.ClassId == classId)
            .MaxAsync(l => l.SortNo, ct)
        ?? 0;

    public Task<long?> ClassIdAsync(long lessonId, CancellationToken ct) =>
        db.Set<Lesson>()
            .Where(l => l.Id == lessonId)
            .Select(l => l.ClassId)
            .SingleOrDefaultAsync(ct);

    public Task<Lesson?> LessonAsync(long id, CancellationToken ct) =>
        db.Set<Lesson>().SingleOrDefaultAsync(l => l.Id == id, ct);

    public Task<LessonVersion?> VersionAsync(
        long lessonId,
        long versionId,
        CancellationToken ct
    ) =>
        db.Set<LessonVersion>()
            .SingleOrDefaultAsync(
                v => v.LessonId == lessonId && v.Id == versionId,
                ct
            );

    public Task<LessonVersion?> LiveAsync(
        long lessonId,
        CancellationToken ct
    ) =>
        db.Set<LessonVersion>()
            .SingleOrDefaultAsync(
                v => v.LessonId == lessonId && v.State == "Live",
                ct
            );

    public async Task<int> LastNumberAsync(
        long lessonId,
        CancellationToken ct
    ) =>
        await db.Set<LessonVersion>()
            .Where(v => v.LessonId == lessonId)
            .MaxAsync(v => (int?)v.VersionNo, ct)
        ?? 0;

    public Task<bool> HasDraftAsync(long lessonId, CancellationToken ct) =>
        db.Set<LessonVersion>()
            .AnyAsync(v => v.LessonId == lessonId && v.State == "Draft", ct);

    public async Task<IReadOnlyList<LessonPart>> PartsAsync(
        long versionId,
        CancellationToken ct
    )
    {
        var blocks = await db.Set<LessonBlock>()
            .AsNoTracking()
            .Where(b => b.VersionId == versionId)
            .OrderBy(b => b.SortNo)
            .ToListAsync(ct);
        var choices = (
            await (
                from c in db.Set<Choice>().AsNoTracking()
                join b in db.Set<LessonBlock>() on c.BlockId equals b.Id
                where b.VersionId == versionId
                orderby c.ChoiceNo
                select c
            ).ToListAsync(ct)
        ).ToLookup(c => c.BlockId);
        return blocks
            .Select(b => new LessonPart(b, choices[b.Id].ToArray()))
            .ToArray();
    }

    public async Task<IReadOnlyList<Asset>> AssetsAsync(
        long[] ids,
        CancellationToken ct
    ) =>
        await db.Set<Asset>()
            .AsNoTracking()
            .Where(a => ids.Contains(a.Id))
            .ToListAsync(ct);

    public Task<bool> HasIssuesAsync(long versionId, CancellationToken ct) =>
        db
            .Database.SqlQuery<int>(
                $"SELECT 1 AS [Value] FROM catalog.vPublishIssues WITH (HOLDLOCK) WHERE VersionId={versionId}"
            )
            .AnyAsync(ct);

    public async Task ClearDraftAsync(
        LessonVersion version,
        CancellationToken ct
    )
    {
        // A child-only edit must also advance the parent's concurrency token.
        db.Entry(version).Property(v => v.Title).IsModified = true;
        var blocks = db.Set<LessonBlock>()
            .Where(b => b.VersionId == version.Id);
        await db.Set<Choice>()
            .Where(c => blocks.Any(b => b.Id == c.BlockId))
            .ExecuteDeleteAsync(ct);
        await db.Set<VersionTopic>()
            .Where(t => t.VersionId == version.Id)
            .ExecuteDeleteAsync(ct);
        await blocks.ExecuteDeleteAsync(ct);
    }

    public void Add(Lesson lesson) => db.Add(lesson);

    public void Add(LessonVersion version) => db.Add(version);

    public void Add(LessonBlock block) => db.Add(block);

    public void Add(Choice choice) => db.Add(choice);

    public void Add(VersionTopic topic) => db.Add(topic);
}
