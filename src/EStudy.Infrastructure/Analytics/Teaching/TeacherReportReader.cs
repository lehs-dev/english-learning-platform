using EStudy.Application.Analytics.Teaching;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Discussions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Teaching;

internal sealed class TeacherReportReader(StudyDbContext db)
    : ITeacherReportReader
{
    private IQueryable<CourseVersion> Versions(Guid teacher) =>
        db
            .CourseVersions.AsNoTracking()
            .Where(version => version.AuthorId == teacher);

    public async Task<(
        ReportCourse[] Courses,
        ReportLesson[] Lessons
    )> CatalogAsync(Guid teacher, CancellationToken ct)
    {
        var versions = Versions(teacher);
        var courses = await versions
            .OrderBy(version => version.Title)
            .ThenByDescending(version => version.Number)
            .Select(version => new ReportCourse(
                version.Id,
                version.Title,
                version.Number,
                version.Status.ToString()
            ))
            .ToArrayAsync(ct);
        var lessons = await (
            from version in versions
            from lesson in version.Lessons
            orderby version.Title, version.Number descending, lesson.Position, lesson.Id
            select new ReportLesson(lesson.Id, lesson.Title, version.Id)
        ).ToArrayAsync(ct);
        return (courses, lessons);
    }

    public async Task<TeacherReportFacts> ReadAsync(
        Guid teacher,
        TeacherReportFilter filter,
        CancellationToken ct
    )
    {
        var versions = Versions(teacher);
        var beginning = filter.Beginning;
        var until = filter.Until;
        var lessonId = filter.LessonId;
        var status = filter.Status;
        var scoped = versions.Where(version =>
            (
                !filter.CourseVersionId.HasValue
                || version.Id == filter.CourseVersionId
            ) && (!status.HasValue || version.Status == status.Value)
        );
        var scopedEnrollments =
            from enrollment in db.Enrollments.AsNoTracking()
            join version in scoped
                on enrollment.CourseVersionId equals version.Id
            where enrollment.Status != EnrollmentStatus.Withdrawn
            select enrollment;
        var enrollments = await scopedEnrollments
            .Where(enrollment =>
                enrollment.EnrolledAt >= beginning
                && enrollment.EnrolledAt < until
            )
            .Select(enrollment => enrollment.UserId)
            .ToArrayAsync(ct);
        var eligibleByCourse = await scopedEnrollments
            .Where(enrollment => enrollment.EnrolledAt < until)
            .GroupBy(enrollment => enrollment.CourseVersionId)
            .Select(group => new { id = group.Key, count = group.Count() })
            .ToDictionaryAsync(row => row.id, row => row.count, ct);
        var firstCompletions = await TeachingActivity
            .FirstCompletions(
                db,
                scopedEnrollments.Where(enrollment =>
                    enrollment.EnrolledAt < until
                )
            )
            .ToArrayAsync(ct);
        var sessions =
            from session in db.Sessions.AsNoTracking()
            join enrollment in scopedEnrollments
                on session.EnrollmentId equals enrollment.Id
            where !lessonId.HasValue || session.LessonId == lessonId
            select session;
        return new(
            enrollments,
            eligibleByCourse,
            firstCompletions,
            await LessonResultsAsync(sessions, beginning, until, ct),
            await QuizResultsAsync(sessions, beginning, until, ct),
            await UnansweredAsync(scoped, teacher, filter, ct)
        );
    }

    private static Task<
        Dictionary<Guid, (int Completed, int Passed)>
    > LessonResultsAsync(
        IQueryable<Session> sessions,
        DateTimeOffset beginning,
        DateTimeOffset until,
        CancellationToken ct
    ) =>
        sessions
            .Where(session =>
                session.Status == SessionStatus.Completed
                && session.CompletedAt >= beginning
                && session.CompletedAt < until
                && session.Completion != null
            )
            .GroupBy(session => session.LessonId)
            .Select(group => new
            {
                id = group.Key,
                completed = group
                    .Select(session => session.EnrollmentId)
                    .Distinct()
                    .Count(),
                passed = group
                    .Where(session => session.Completion!.Passed == true)
                    .Select(session => session.EnrollmentId)
                    .Distinct()
                    .Count(),
            })
            .ToDictionaryAsync(
                row => row.id,
                row => (row.completed, row.passed),
                ct
            );

    private Task<
        Dictionary<Guid, (int Attempts, decimal? Average)>
    > QuizResultsAsync(
        IQueryable<Session> sessions,
        DateTimeOffset beginning,
        DateTimeOffset until,
        CancellationToken ct
    ) =>
        (
            from answer in db.Set<AnswerSubmission>().AsNoTracking()
            join session in sessions.WithVisibleScores()
                on answer.SessionId equals session.Id
            where
                answer.EvaluatorVersion == QuizExercise.Version
                && answer.OccurredAt >= beginning
                && answer.OccurredAt < until
            group answer by session.LessonId into grouped
            select new
            {
                id = grouped.Key,
                total = grouped.Count(),
                average = grouped.Average(answer =>
                    100m * answer.EarnedPoints / answer.MaxPoints
                ),
            }
        ).ToDictionaryAsync(
            row => row.id,
            row => (row.total, (decimal?)row.average),
            ct
        );

    private Task<Dictionary<Guid, int>> UnansweredAsync(
        IQueryable<CourseVersion> scoped,
        Guid teacher,
        TeacherReportFilter filter,
        CancellationToken ct
    )
    {
        var lessonId = filter.LessonId;
        var beginning = filter.Beginning;
        var until = filter.Until;
        var comments = db.Set<DiscussionCommentRow>().AsNoTracking();
        return (
            from root in comments
            join version in scoped on root.CourseVersionId equals version.Id
            where
                root.ParentId == null
                && root.AuthorKind == "Learner"
                && root.RemovedAt == null
                && root.CreatedAt >= beginning
                && root.CreatedAt < until
                && (!lessonId.HasValue || root.LessonId == lessonId)
                && !comments.Any(reply =>
                    reply.ParentId == root.Id
                    && reply.AuthorId == teacher
                    && reply.RemovedAt == null
                )
            group root by root.LessonId into grouped
            select new { id = grouped.Key, count = grouped.Count() }
        ).ToDictionaryAsync(row => row.id, row => row.count, ct);
    }
}
