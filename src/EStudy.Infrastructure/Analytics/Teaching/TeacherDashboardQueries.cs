using EStudy.Application.Analytics.Teaching;
using EStudy.Application.Identity;
using EStudy.Application.SelfStudy;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Analytics.Shared;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Discussions;
using EStudy.Infrastructure.SelfStudy.Dashboard;
using EStudy.Infrastructure.Site;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.Analytics.Shared.StaffActivity;

namespace EStudy.Infrastructure.Analytics.Teaching;

public sealed class TeacherDashboardQueries(
    StudyDbContext db,
    SiteQueries site,
    TimeProvider clock
) : ITeacherReportingQueries
{
    public async Task<object> TeacherDashboardAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        var teacher = actor.Id;
        var versions = db
            .CourseVersions.AsNoTracking()
            .Where(v => v.AuthorId == teacher);
        var enrollmentRows = await (
            from enrollment in db.Enrollments.AsNoTracking()
            join version in db.CourseVersions
                on enrollment.CourseVersionId equals version.Id
            join account in db.AccountStates
                on enrollment.UserId equals account.UserId
            where
                version.AuthorId == teacher
                && enrollment.Status != EnrollmentStatus.Withdrawn
            orderby version.Title, account.DisplayName
            select new
            {
                enrollment.Id,
                versionId = version.Id,
                courseTitle = version.Title,
                learnerId = account.UserId,
                name = account.DisplayName,
                status = enrollment.Status.ToString(),
                enrollment.EnrolledAt,
                totalLessons = version.Lessons.Count,
                lastActivity = db
                    .Sessions.Where(s => s.EnrollmentId == enrollment.Id)
                    .Max(s => (DateTimeOffset?)s.UpdatedAt),
                completed = db.Sessions.Count(s =>
                    s.EnrollmentId == enrollment.Id
                    && s.Status == SessionStatus.Completed
                ),
            }
        ).ToListAsync(ct);
        var enrollmentIds = enrollmentRows.Select(row => row.Id).ToArray();
        var firstCompletions = await LessonCompletions(
                db.Enrollments.AsNoTracking()
                    .Where(enrollment => enrollmentIds.Contains(enrollment.Id))
            )
            .ToArrayAsync(ct);
        var completedByEnrollment = firstCompletions.ToLookup(row =>
            row.EnrollmentId
        );
        var quizScores = await (
            from attempt in db.Set<AnswerSubmission>().AsNoTracking()
            join session in db.Sessions.AsNoTracking()
                on attempt.SessionId equals session.Id
            where
                enrollmentIds.Contains(session.EnrollmentId)
                && attempt.EvaluatorVersion == QuizExercise.Version
                && (
                    session.Mode != SessionMode.Test
                    || session.Status == SessionStatus.Completed
                )
            group attempt by session.EnrollmentId into grouped
            select new
            {
                id = grouped.Key,
                score = grouped.Max(attempt =>
                    100m * attempt.EarnedPoints / attempt.MaxPoints
                ),
            }
        ).ToDictionaryAsync(row => row.id, row => row.score, ct);
        var roster = enrollmentRows
            .Select(row =>
            {
                var completions = completedByEnrollment[row.Id];
                var completedLessons = completions.Count();
                return new
                {
                    row.Id,
                    row.versionId,
                    row.courseTitle,
                    row.learnerId,
                    row.name,
                    row.status,
                    row.EnrolledAt,
                    row.lastActivity,
                    row.completed,
                    row.totalLessons,
                    completedLessons,
                    completedAt = row.totalLessons > 0
                    && completedLessons >= row.totalLessons
                        ? completions.Max(completion =>
                            completion.FirstCompletedAt
                        )
                        : (DateTimeOffset?)null,
                    bestQuizPercent = quizScores.TryGetValue(
                        row.Id,
                        out var score
                    )
                        ? score
                        : (decimal?)null,
                };
            })
            .ToArray();
        var since = clock.GetUtcNow().AddDays(-30);
        var learners = roster
            .DistinctBy(row => row.learnerId)
            .ToDictionary(row => row.learnerId, row => row.name);
        var learnerIds = learners.Keys.ToArray();
        var levels = await db
            .LearningProfiles.AsNoTracking()
            .Where(row => learnerIds.Contains(row.UserId))
            .GroupBy(row => row.Level)
            .Select(group => new { level = group.Key, count = group.Count() })
            .ToListAsync(ct);
        var recent = await StudyActivityQueries.CourseActivityAsync(
            db,
            since,
            teacher,
            ct
        );
        var graded = recent.Where(row => row.Percent.HasValue).ToArray();
        return new
        {
            roster,
            learnerCount = learners.Count,
            enrollmentCount = roster.Length,
            completedCourseEnrollments = roster.Count(row =>
                row.completedAt.HasValue
            ),
            enrollmentStatuses = roster
                .GroupBy(row => row.status)
                .Select(group => new
                {
                    status = group.Key,
                    count = group.Count(),
                }),
            levels = levels.Select(level => new
            {
                level = level.level.ToString(),
                level.count,
            }),
            scoredSessions = graded.Length,
            averageScore = graded.Length == 0
                ? (decimal?)null
                : graded.Average(row => row.Percent),
            recentActivity = Recent(recent, learners),
            canCreateCourses = actor.Has(Permissions.Create),
            courseCount = await versions.CountAsync(ct),
            publishedCourseCount = await site.PublishedCourses.CountAsync(
                v => v.AuthorId == teacher,
                ct
            ),
        };
    }

    private IQueryable<LessonCompletion> LessonCompletions(
        IQueryable<Enrollment> enrollments
    ) =>
        from session in db.Sessions.AsNoTracking()
        join enrollment in enrollments
            on new { session.EnrollmentId, session.CourseVersionId } equals new
            {
                EnrollmentId = enrollment.Id,
                enrollment.CourseVersionId,
            }
        where
            session.Status == SessionStatus.Completed
            && session.Completion != null
            && session.CompletedAt != null
        group session by new
        {
            session.EnrollmentId,
            session.CourseVersionId,
            session.LessonId,
        } into lesson
        select new LessonCompletion(
            lesson.Key.EnrollmentId,
            lesson.Key.CourseVersionId,
            lesson.Key.LessonId,
            lesson.Min(session => session.CompletedAt!.Value)
        );

    public async Task<object> TeacherReportAsync(
        Actor actor,
        DateOnly? start,
        DateOnly? end,
        Guid? courseVersionId,
        Guid? lessonId,
        string? courseStatus,
        CancellationToken ct
    )
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(
            now.ToOffset(TimeSpan.FromHours(7)).DateTime
        );
        var last = end ?? today;
        if (last.Year is < 2000 or > 2100)
            throw SelfStudyErrors.Invalid(
                "Chọn ngày kết thúc từ năm 2000 đến 2100."
            );
        var first = start ?? last.AddDays(-29);
        if (
            first.Year < 2000
            || first > last
            || last.DayNumber - first.DayNumber > 365
        )
            throw SelfStudyErrors.Invalid(
                "Chọn khoảng ngày hợp lệ tối đa 366 ngày."
            );
        var beginning = new DateTimeOffset(
            first.ToDateTime(TimeOnly.MinValue),
            TimeSpan.FromHours(7)
        ).ToUniversalTime();
        var until = new DateTimeOffset(
            last.AddDays(1).ToDateTime(TimeOnly.MinValue),
            TimeSpan.FromHours(7)
        ).ToUniversalTime();

        var versions = db
            .CourseVersions.AsNoTracking()
            .Where(version => version.AuthorId == actor.Id);
        var courses = await versions
            .OrderBy(version => version.Title)
            .ThenByDescending(version => version.Number)
            .Select(version => new
            {
                version.Id,
                version.Title,
                version.Number,
                status = version.Status.ToString(),
            })
            .ToArrayAsync(ct);
        PublicationStatus? status = null;
        if (!string.IsNullOrEmpty(courseStatus))
        {
            if (
                !Enum.GetNames<PublicationStatus>()
                    .Contains(courseStatus, StringComparer.Ordinal)
            )
                throw SelfStudyErrors.Invalid(
                    "Chọn trạng thái phiên bản khóa hợp lệ."
                );
            status = Enum.Parse<PublicationStatus>(courseStatus);
        }
        if (
            courseVersionId.HasValue
            && !courses.Any(course => course.Id == courseVersionId)
        )
            throw SelfStudyErrors.Missing();
        var lessons = await (
            from version in versions
            from lesson in version.Lessons
            orderby version.Title, version.Number descending, lesson.Position, lesson.Id
            select new
            {
                lesson.Id,
                lesson.Title,
                versionId = version.Id,
            }
        ).ToArrayAsync(ct);
        var selectedLesson = lessons.SingleOrDefault(lesson =>
            lesson.Id == lessonId
        );
        if (
            lessonId.HasValue
            && (
                selectedLesson is null
                || courseVersionId.HasValue
                    && selectedLesson.versionId != courseVersionId
            )
        )
            throw SelfStudyErrors.Missing();
        var selectedVersion = courseVersionId ?? selectedLesson?.versionId;
        var scoped = versions.Where(version =>
            (!selectedVersion.HasValue || version.Id == selectedVersion)
            && (!status.HasValue || version.Status == status.Value)
        );
        var selectedCourses = courses
            .Where(course =>
                (!selectedVersion.HasValue || course.Id == selectedVersion)
                && (!status.HasValue || course.status == courseStatus)
            )
            .ToArray();
        var selectedCourseIds = selectedCourses
            .Select(course => course.Id)
            .ToHashSet();
        var selectedLessons = lessons.Where(lesson =>
            selectedCourseIds.Contains(lesson.versionId)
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
        var lessonCounts = lessons.ToLookup(row => row.versionId);
        var firstCompletions = await LessonCompletions(
                scopedEnrollments.Where(enrollment =>
                    enrollment.EnrolledAt < until
                )
            )
            .ToArrayAsync(ct);
        var graduated = firstCompletions
            .GroupBy(row => (row.EnrollmentId, row.CourseVersionId))
            .Where(group =>
                group.Count() == lessonCounts[group.Key.CourseVersionId].Count()
            )
            .Select(group => new
            {
                group.Key.CourseVersionId,
                at = group.Max(row => row.FirstCompletedAt),
            })
            .Where(row => row.at >= beginning && row.at < until)
            .ToLookup(row => row.CourseVersionId);
        var sessions =
            from session in db.Sessions.AsNoTracking()
            join enrollment in scopedEnrollments
                on session.EnrollmentId equals enrollment.Id
            where !lessonId.HasValue || session.LessonId == lessonId
            select session;
        var completions = await sessions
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
            .ToDictionaryAsync(row => row.id, ct);
        var quizzes = await (
            from answer in db.Set<AnswerSubmission>().AsNoTracking()
            join session in sessions on answer.SessionId equals session.Id
            where
                answer.EvaluatorVersion == QuizExercise.Version
                && answer.OccurredAt >= beginning
                && answer.OccurredAt < until
                && (
                    session.Mode != SessionMode.Test
                    || session.Status == SessionStatus.Completed
                )
            group answer by session.LessonId into grouped
            select new
            {
                id = grouped.Key,
                total = grouped.Count(),
                average = grouped.Average(answer =>
                    100m * answer.EarnedPoints / answer.MaxPoints
                ),
            }
        ).ToDictionaryAsync(row => row.id, ct);
        var comments = db.Set<DiscussionCommentRow>().AsNoTracking();
        var unanswered = await (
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
                    && reply.AuthorId == actor.Id
                    && reply.RemovedAt == null
                )
            group root by root.LessonId into grouped
            select new { id = grouped.Key, count = grouped.Count() }
        ).ToDictionaryAsync(row => row.id, row => row.count, ct);
        return new
        {
            first,
            last,
            courses,
            lessons,
            enrollments = enrollments.Length,
            learners = enrollments.Distinct().Count(),
            courseRows = selectedCourses.Select(course => new
            {
                course.Id,
                course.Title,
                course.Number,
                course.status,
                enrollments = eligibleByCourse.GetValueOrDefault(course.Id),
                completed = graduated[course.Id].Count(),
            }),
            rows = selectedLessons
                .Where(lesson => !lessonId.HasValue || lesson.Id == lessonId)
                .Select(lesson => new
                {
                    lesson.Id,
                    lesson.Title,
                    lesson.versionId,
                    completed = completions
                        .GetValueOrDefault(lesson.Id)
                        ?.completed
                        ?? 0,
                    passed = completions.GetValueOrDefault(lesson.Id)?.passed
                        ?? 0,
                    enrollments = eligibleByCourse.GetValueOrDefault(
                        lesson.versionId
                    ),
                    quizAttempts = quizzes.GetValueOrDefault(lesson.Id)?.total
                        ?? 0,
                    averageQuiz = quizzes.GetValueOrDefault(lesson.Id)?.average,
                    unanswered = unanswered.GetValueOrDefault(lesson.Id),
                }),
        };
    }
}
