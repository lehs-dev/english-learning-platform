using EStudy.Application.Catalog;
using EStudy.Domain.Catalog;
using EStudy.Domain.Classroom;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Catalog;

internal sealed class LibraryQueries(PlatformDbContext db) : ILibraryQueries
{
    public Task<List<Topic>> TopicsAsync(
        string? module,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<Topic>(
                $"""
SELECT t.* FROM catalog.Topics t WHERE {module} IS NULL OR EXISTS(SELECT 1 FROM catalog.VersionTopics a JOIN catalog.vAvailableLessons v ON a.VersionId=v.VersionId WHERE a.TopicId=t.Id AND v.Module={module} AND v.ClassId IS NULL)
ORDER BY t.SortNo,t.Id
"""
            )
            .ToListAsync(ct);

    public Task<List<PublishedLesson>> PublishedAsync(CancellationToken ct) =>
        db
            .Database.SqlQueryRaw<PublishedLesson>(
                "SELECT LessonId,VersionId,Module,Title,Cefr,Minutes FROM catalog.vAvailableLessons WHERE ClassId IS NULL ORDER BY LessonId"
            )
            .ToListAsync(ct);

    public Task<List<VersionTopic>> TopicsForAsync(
        long[] ids,
        CancellationToken ct
    ) =>
        db.Set<VersionTopic>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.VersionId))
            .OrderBy(x => x.TopicId)
            .ToListAsync(ct);

    public Task<List<StudioLesson>> StudioAsync(
        Guid editor,
        bool all,
        CancellationToken ct
    ) =>
        (
            from l in db.Set<Lesson>().AsNoTracking()
            where
                all
                || db.Set<TeachingClass>()
                    .Any(c => c.Id == l.ClassId && c.TeacherId == editor)
            orderby l.Id descending
            select new StudioLesson(
                l,
                db.Set<LessonVersion>()
                    .Where(v => v.LessonId == l.Id && v.State == "Draft")
                    .OrderByDescending(v => v.VersionNo)
                    .FirstOrDefault(),
                db.Set<LessonVersion>()
                    .FirstOrDefault(v =>
                        v.LessonId == l.Id && v.State == "Live"
                    )
            )
        ).ToListAsync(ct);
}
