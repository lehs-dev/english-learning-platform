using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Media;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Media;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseStore(
    StudyDbContext db,
    StudyMediaPolicy mediaPolicy
) : ICourseRepository
{
    public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) =>
        db
            .CourseVersions.Include(course => course.Lessons)
            .Include(course => course.Sections)
                .ThenInclude(section => section.Lessons)
                    .ThenInclude(lesson => lesson.Blocks)
                        .ThenInclude(block => block.Exercise)
            .Include(course => course.Lessons)
                .ThenInclude(lesson => lesson.Blocks)
                    .ThenInclude(block => block.Video)
            .Include(course => course.Topics)
            .Include(course => course.ReviewRequests)
            .Include(course => course.Contributors)
            .SingleOrDefaultAsync(course => course.Id == id, ct);

    public Task<bool> CanAuthorAsync(
        CourseVersion version,
        Actor actor,
        CancellationToken ct
    )
    {
        if (version.AuthorId == actor.Id)
            return Task.FromResult(true);
        if (
            actor.AccountKind != "Teacher"
            || actor.Has(Permissions.AdminAccess)
        )
            return Task.FromResult(false);

        return db.CourseVersions.AnyAsync(
            v =>
                v.Id == version.Id
                && TeacherAccessQuery
                    .EligibleTeachers(db, Permissions.ManageOwnTeacherProfile)
                    .Contains(actor.Id)
                && db.Set<TeacherCourseScope>()
                    .Any(scope =>
                        scope.TeacherId == actor.Id
                        && scope.CourseId == v.CourseId
                        && scope.Authoring
                    )
                && !db.CourseVersions.Any(other =>
                    other.CourseId == v.CourseId
                    && (
                        other.AuthorId != v.AuthorId
                        || !other.ContributorProvenanceComplete
                    )
                ),
            ct
        );
    }

    public Task<Guid?> FindLinkedAccountAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        db.Set<TeacherAccountLink>()
            .AsNoTracking()
            .Where(x => x.LearnerId == userId || x.TeacherId == userId)
            .Select(x =>
                (Guid?)(x.LearnerId == userId ? x.TeacherId : x.LearnerId)
            )
            .SingleOrDefaultAsync(ct);

    public async Task RequireReadyMediaAsync(
        CourseVersion version,
        CancellationToken ct
    )
    {
        var blocks = version.Lessons.SelectMany(lesson => lesson.Blocks);
        var bindings = blocks
            .Where(block => block.Video is not null)
            .SelectMany(block =>
                new[]
                {
                    (
                        (Guid?)block.Video!.VideoAssetId,
                        block.IsAudio ? "audio" : "video"
                    ),
                    (block.Video.CaptionsAssetId, "text/vtt"),
                    (block.Video.TranscriptAssetId, "text/plain"),
                }
            )
            .Concat(
                blocks
                    .Where(block =>
                        block.Exercise?.EvaluatorVersion == QuizExercise.Version
                    )
                    .SelectMany(block =>
                        QuizExercise
                            .Read(block.Payload, block.Exercise!.AnswerJson)
                            .Prompt.Questions
                    )
                    .Select(question => (question.AudioAssetId, "audio"))
            )
            .Distinct();
        foreach (var (id, mimeType) in bindings)
        {
            if (id is not Guid assetId)
                continue;
            var asset = await db.Set<MediaAsset>()
                .AsNoTracking()
                .SingleOrDefaultAsync(row => row.Id == assetId, ct);
            if (
                asset is { Status: MediaStatus.Ready }
                && StudyMediaPolicy.Matches(asset.MimeType, mimeType)
                && mediaPolicy.IsApproved(asset)
            )
            {
                var payload = await db.Set<PrivateMediaPayload>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(row => row.AssetId == assetId, ct);
                if (payload?.ReadVerified(asset) is not null)
                    continue;
            }
            throw new UseCaseException(
                409,
                "media.course_resource_unavailable",
                "Media, phụ đề hoặc bản chép lời của khóa chưa sẵn sàng."
            );
        }
    }

    public Task<int?> FindLatestOwnedVersionNumberAsync(
        Guid courseId,
        Guid authorId,
        CancellationToken ct
    ) =>
        db
            .CourseVersions.Where(version => version.CourseId == courseId)
            .GroupBy(version => version.CourseId)
            .Where(versions =>
                versions.All(version => version.AuthorId == authorId)
            )
            .Select(versions => (int?)versions.Max(version => version.Number))
            .SingleOrDefaultAsync(ct);

    public void Add(CourseVersion version)
    {
        // Topics are predefined seed rows: attach them as unchanged so EF only
        // inserts the VersionTopics join rows, never duplicate Topic rows.
        foreach (var topic in version.Topics)
            db.Attach(topic);
        db.CourseVersions.Add(version);
    }
}
