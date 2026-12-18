using EStudy.Application.Catalog;
using EStudy.Domain.Catalog;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Catalog;

internal sealed class SqlLearningPathStore(PlatformDbContext db)
    : ILearningPathStore
{
    public Task<List<LearningPathVersion>> DraftsAsync(CancellationToken ct) =>
        db.Set<LearningPathVersion>()
            .AsNoTracking()
            .Where(x =>
                x.State == "Draft"
                && !db.Set<LearningPathVersion>()
                    .Any(y =>
                        y.PathKey == x.PathKey && y.VersionNo > x.VersionNo
                    )
            )
            .OrderByDescending(x => x.Id)
            .ToListAsync(ct);

    public Task<LearningPathVersion?> LatestAsync(
        Guid key,
        CancellationToken ct
    ) =>
        db.Set<LearningPathVersion>()
            .Where(p => p.PathKey == key)
            .OrderByDescending(p => p.VersionNo)
            .FirstOrDefaultAsync(ct);

    public Task<LearningPathVersion?> LiveAsync(
        Guid key,
        CancellationToken ct
    ) =>
        db.Set<LearningPathVersion>()
            .SingleOrDefaultAsync(
                p => p.PathKey == key && p.State == "Live",
                ct
            );

    public Task<LearningPathVersion?> FindAsync(
        Guid key,
        long id,
        CancellationToken ct
    ) =>
        db.Set<LearningPathVersion>()
            .SingleOrDefaultAsync(p => p.PathKey == key && p.Id == id, ct);

    public async Task<IReadOnlyList<PathGroup>> GroupsAsync(
        long id,
        CancellationToken ct
    ) =>
        await db.Set<PathGroup>()
            .AsNoTracking()
            .Where(g => g.PathId == id)
            .OrderBy(g => g.SortNo)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PathItem>> ItemsAsync(
        long id,
        CancellationToken ct
    ) =>
        await (
            from i in db.Set<PathItem>().AsNoTracking()
            join g in db.Set<PathGroup>() on i.GroupId equals g.Id
            where g.PathId == id
            orderby g.SortNo, i.SortNo
            select i
        ).ToListAsync(ct);

    public async Task<IReadOnlyList<Lesson>> LessonsAsync(
        long[] ids,
        CancellationToken ct
    ) =>
        await db.Set<Lesson>()
            .AsNoTracking()
            .Where(l => ids.Contains(l.Id))
            .ToListAsync(ct);

    public async Task<bool> AllAvailableAsync(long id, CancellationToken ct) =>
        !await db
            .Database.SqlQuery<int>(
                $"""
SELECT 1 AS [Value] FROM catalog.PathGroups AS g
JOIN catalog.PathItems AS i ON i.GroupId=g.Id
LEFT JOIN catalog.vAvailableLessons AS v WITH (HOLDLOCK) ON v.LessonId=i.LessonId
WHERE g.PathId={id} AND (v.LessonId IS NULL OR v.ClassId IS NOT NULL)
"""
            )
            .AnyAsync(ct);

    public void Add(LearningPathVersion path) => db.Add(path);

    public void Add(PathGroup group) => db.Add(group);

    public void Add(PathItem item) => db.Add(item);
}
