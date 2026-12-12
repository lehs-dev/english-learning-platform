using EStudy.Application.Content;
using EStudy.Application.Media;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.Media;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseCatalogStore(
    StudyDbContext db,
    StudyMediaPolicy mediaPolicy
) : ICourseCatalogReader
{
    public async Task<CatalogPage> CatalogAsync(
        CatalogFilter filter,
        CancellationToken ct
    )
    {
        const int pageSize = 30;
        var query = ActivePublications();
        if (filter.Level.HasValue)
            query = query.Where(c => c.Level == filter.Level.Value);
        // SQL Server default collation is case-insensitive; Contains maps to
        // a parameterized LIKE, so search text cannot inject a pattern.
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(c => c.Title.Contains(filter.Search!));
        // Filter the version's own topics (not other versions of its course).
        // Any translates to EXISTS, preserving one row per version.
        if (filter.TopicSlug is { } slug)
            query = query.Where(c => c.Topics.Any(t => t.Slug == slug));
        if (filter.SkillSlug is { } skill)
            query = query.Where(c => c.Topics.Any(t => t.Slug == skill));
        if (filter.TeacherId is Guid teacher)
            query = query.Where(c => c.AuthorId == teacher);
        if (filter.Paid is bool paid)
            query = query.Where(c => (c.PriceVnd > 0) == paid);
        if (filter.ExcludeEnrolledBy is Guid learner)
        {
            var ownedCourses =
                from enrollment in db.Enrollments
                join version in db.CourseVersions
                    on enrollment.CourseVersionId equals version.Id
                where
                    enrollment.UserId == learner
                    && enrollment.Status != EnrollmentStatus.Withdrawn
                select version.CourseId;
            query = query.Where(course =>
                !ownedCourses.Contains(course.CourseId)
            );
        }
        var total = await query.CountAsync(ct);
        var totalPages = (total + pageSize - 1) / pageSize;
        var page = Math.Clamp(filter.Page, 1, 1000);
        var rows = await query
            .OrderByDescending(c => c.PublishedAt)
            .ThenBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.CourseId,
                c.Title,
                c.Level,
                c.PublishedAt,
                c.PriceVnd,
                TeacherName = db
                    .AccountStates.Where(a =>
                        a.UserId == c.AuthorId && !a.IsSuspended
                    )
                    .Select(a => a.DisplayName)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);
        return new CatalogPage(
            rows.Select(c => new CatalogItem(
                    c.Id,
                    c.Title,
                    c.Level.ToString(),
                    c.PublishedAt,
                    c.PriceVnd,
                    c.TeacherName,
                    c.CourseId
                ))
                .ToArray(),
            total,
            page,
            pageSize,
            totalPages
        );
    }

    public async Task<CoursePreview?> PreviewAsync(
        Guid id,
        string? topicSlug,
        CancellationToken ct
    )
    {
        var query = ActivePublications().Where(c => c.Id == id);
        if (topicSlug is not null)
            query = query.Where(c => c.Topics.Any(t => t.Slug == topicSlug));
        return await ReadPreviewAsync(query, ct);
    }

    internal Task<CoursePreview?> PinnedOutlineAsync(
        Guid id,
        CancellationToken ct
    ) =>
        ReadPreviewAsync(
            ReadableVersions().Where(version => version.Id == id),
            ct
        );

    private async Task<CoursePreview?> ReadPreviewAsync(
        IQueryable<CourseVersion> query,
        CancellationToken ct
    )
    {
        var course = await query
            .Include(c => c.Sections)
                .ThenInclude(s => s.Lessons)
            .Include(c => c.Topics)
            .SingleOrDefaultAsync(ct);
        if (course is null)
            return null;
        var teacherName = await db
            .AccountStates.Where(a =>
                a.UserId == course.AuthorId && !a.IsSuspended
            )
            .Select(a => a.DisplayName)
            .SingleOrDefaultAsync(ct);
        var lessons = course
            .Sections.OrderBy(section => section.Position)
            .SelectMany(section =>
                section.Lessons.OrderBy(lesson => lesson.Position)
            )
            .ToArray();
        var lessonIds = lessons.Select(lesson => lesson.Id).ToArray();
        var quizzes = await db
            .ContentBlocks.AsNoTracking()
            .Where(block =>
                lessonIds.Contains(block.LessonId)
                && block.Type == BlockType.Exercise
                && block.SchemaVersion == QuizExercise.Version
                && block.Exercise != null
                && block.Exercise.EvaluatorVersion == QuizExercise.Version
            )
            .GroupBy(block => block.LessonId)
            .Select(group => new
            {
                LessonId = group.Key,
                Count = group.Count(),
            })
            .ToDictionaryAsync(row => row.LessonId, row => row.Count, ct);
        var media = await ReadOutlineMediaAsync(lessonIds, ct);
        var previewLessons = lessons
            .Select(lesson => new PreviewLessonDto(
                lesson.Id,
                lesson.Title,
                lesson.Position,
                quizzes.GetValueOrDefault(lesson.Id),
                media[lesson.Id].Count(kind => kind == "video"),
                media[lesson.Id].Count(kind => kind == "audio")
            ))
            .ToArray();
        return new CoursePreview(
            course.Id,
            course.CourseId,
            course.Title,
            course.Level.ToString(),
            course.PublishedAt,
            previewLessons,
            course.PriceVnd,
            course.Summary,
            course.Objective,
            teacherName is null ? null : course.AuthorId,
            teacherName,
            course
                .Topics.OrderBy(t => t.Slug)
                .Select(t => new TopicDto(t.Slug, t.Name))
                .ToArray()
        );
    }

    private async Task<ILookup<Guid, string>> ReadOutlineMediaAsync(
        Guid[] lessonIds,
        CancellationToken ct
    )
    {
        var media = await (
            from block in db.ContentBlocks.AsNoTracking()
            join attachment in db.Set<VideoAttachment>()
                on block.Id equals attachment.BlockId
            join asset in db.Set<MediaAsset>()
                on attachment.VideoAssetId equals asset.Id
            where
                lessonIds.Contains(block.LessonId)
                && block.Type == BlockType.Instruction
                && asset.Status == MediaStatus.Ready
                && db.Set<PrivateMediaPayload>()
                    .Any(payload => payload.AssetId == asset.Id)
            select new
            {
                block.LessonId,
                block.Payload,
                Asset = asset,
            }
        ).ToArrayAsync(ct);
        // Count only direct lesson attachments, using the same payload kind and rights as playback.
        return media
            .Where(row =>
                ContentBlock.HasVideoPayload(row.Payload)
                && mediaPolicy.IsApproved(row.Asset)
            )
            .Select(row => new
            {
                row.LessonId,
                row.Asset.MimeType,
                Kind = ContentBlock.IsAudioPayload(row.Payload)
                    ? "audio"
                    : "video",
            })
            .Where(row => StudyMediaPolicy.Matches(row.MimeType, row.Kind))
            .ToLookup(row => row.LessonId, row => row.Kind);
    }

    private IQueryable<CourseVersion> ReadableVersions() =>
        db
            .CourseVersions.AsNoTracking()
            .Where(version =>
                version.Status == PublicationStatus.Published
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id)
            );

    private IQueryable<CourseVersion> ActivePublications() =>
        ReadableVersions()
            .Where(version =>
                db.Set<PublicationWindow>()
                    .Any(window =>
                        window.CourseVersionId == version.Id
                        && window.EndedAt == null
                    )
            );
}
