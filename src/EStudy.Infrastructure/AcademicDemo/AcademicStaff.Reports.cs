using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStaff
{
    private sealed record LessonCompletion(Guid EnrollmentId, Guid CourseVersionId, Guid LessonId, DateTimeOffset FirstCompletedAt);

    private IQueryable<LessonCompletion> LessonCompletions(IQueryable<Enrollment> enrollments) =>
        from session in db.Sessions.AsNoTracking()
        join enrollment in enrollments on new { session.EnrollmentId, session.CourseVersionId }
            equals new { EnrollmentId = enrollment.Id, enrollment.CourseVersionId }
        where session.Status == SessionStatus.Completed && session.Completion != null && session.CompletedAt != null
        group session by new { session.EnrollmentId, session.CourseVersionId, session.LessonId } into lesson
        select new LessonCompletion(lesson.Key.EnrollmentId, lesson.Key.CourseVersionId, lesson.Key.LessonId,
            lesson.Min(session => session.CompletedAt!.Value));

    public async Task<object> TeacherReportAsync(Actor actor, DateOnly? start, DateOnly? end,
        Guid? courseVersionId, Guid? lessonId, string? courseStatus, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(7)).DateTime);
        var last = end ?? today;
        if (last.Year is < 2000 or > 2100)
            throw AcademicStudy.Invalid("Chọn ngày kết thúc từ năm 2000 đến 2100.");
        var first = start ?? last.AddDays(-29);
        if (first.Year < 2000 || first > last || last.DayNumber - first.DayNumber > 365)
            throw AcademicStudy.Invalid("Chọn khoảng ngày hợp lệ tối đa 366 ngày.");
        var beginning = new DateTimeOffset(first.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime();
        var until = new DateTimeOffset(last.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime();

        var versions = db.CourseVersions.AsNoTracking().Where(version => version.AuthorId == actor.Id);
        var courses = await versions.OrderBy(version => version.Title).ThenByDescending(version => version.Number)
            .Select(version => new { version.Id, version.Title, version.Number, status = version.Status.ToString() }).ToArrayAsync(ct);
        PublicationStatus? status = null;
        if (!string.IsNullOrEmpty(courseStatus))
        {
            if (!Enum.GetNames<PublicationStatus>().Contains(courseStatus, StringComparer.Ordinal))
                throw AcademicStudy.Invalid("Chọn trạng thái phiên bản khóa hợp lệ.");
            status = Enum.Parse<PublicationStatus>(courseStatus);
        }
        if (courseVersionId.HasValue && !courses.Any(course => course.Id == courseVersionId)) throw AcademicStudy.Missing();
        var scoped = versions.Where(version => (!courseVersionId.HasValue || version.Id == courseVersionId) &&
            (!status.HasValue || version.Status == status.Value));
        var lessons = await (from version in versions
                             from lesson in version.Lessons
                             orderby version.Title, version.Number descending, lesson.Position, lesson.Id
                             select new { lesson.Id, lesson.Title, versionId = version.Id }).ToArrayAsync(ct);
        if (lessonId.HasValue && !lessons.Any(lesson => lesson.Id == lessonId && (!courseVersionId.HasValue || lesson.versionId == courseVersionId)))
            throw AcademicStudy.Missing();
        var selectedCourses = courses.Where(course => (!courseVersionId.HasValue || course.Id == courseVersionId) &&
            (!status.HasValue || course.status == courseStatus)).ToArray();
        var selectedCourseIds = selectedCourses.Select(course => course.Id).ToHashSet();
        var selectedLessons = lessons.Where(lesson => selectedCourseIds.Contains(lesson.versionId));

        var scopedEnrollments = from enrollment in db.Enrollments.AsNoTracking()
                                join version in scoped on enrollment.CourseVersionId equals version.Id
                                where enrollment.Status != EnrollmentStatus.Withdrawn
                                select enrollment;
        var enrollments = await scopedEnrollments.Where(enrollment => enrollment.EnrolledAt >= beginning && enrollment.EnrolledAt < until)
            .Select(enrollment => enrollment.UserId).ToArrayAsync(ct);
        var eligibleByCourse = await scopedEnrollments.Where(enrollment => enrollment.EnrolledAt < until)
            .GroupBy(enrollment => enrollment.CourseVersionId).Select(group => new { id = group.Key, count = group.Count() })
            .ToDictionaryAsync(row => row.id, row => row.count, ct);
        var lessonCounts = lessons.ToLookup(row => row.versionId);
        var firstCompletions = await LessonCompletions(scopedEnrollments.Where(enrollment => enrollment.EnrolledAt < until)).ToArrayAsync(ct);
        var graduated = firstCompletions.GroupBy(row => (row.EnrollmentId, row.CourseVersionId))
            .Where(group => group.Count() == lessonCounts[group.Key.CourseVersionId].Count())
            .Select(group => new { group.Key.CourseVersionId, at = group.Max(row => row.FirstCompletedAt) })
            .Where(row => row.at >= beginning && row.at < until).ToLookup(row => row.CourseVersionId);
        var sessions = from session in db.Sessions.AsNoTracking()
                       join enrollment in scopedEnrollments on session.EnrollmentId equals enrollment.Id
                       where !lessonId.HasValue || session.LessonId == lessonId
                       select session;
        var completions = await sessions.Where(session => session.Status == SessionStatus.Completed &&
                session.CompletedAt >= beginning && session.CompletedAt < until && session.Completion != null)
            .GroupBy(session => session.LessonId)
            .Select(group => new { id = group.Key, completed = group.Select(session => session.EnrollmentId).Distinct().Count(),
                passed = group.Where(session => session.Completion!.Passed == true).Select(session => session.EnrollmentId).Distinct().Count() })
            .ToDictionaryAsync(row => row.id, ct);
        var quizzes = await (from answer in db.Set<AnswerSubmission>().AsNoTracking()
                             join session in sessions on answer.SessionId equals session.Id
                             where answer.EvaluatorVersion == QuizExercise.Version && answer.OccurredAt >= beginning && answer.OccurredAt < until &&
                                 (session.Mode != SessionMode.Test || session.Status == SessionStatus.Completed)
                             group answer by session.LessonId into grouped
                             select new { id = grouped.Key, total = grouped.Count(),
                                 average = grouped.Average(answer => 100m * answer.EarnedPoints / answer.MaxPoints) }).ToDictionaryAsync(row => row.id, ct);
        var comments = db.Set<AcademicDiscussionComment>().AsNoTracking();
        var unanswered = await (from root in comments
                                join version in scoped on root.CourseVersionId equals version.Id
                                where root.ParentId == null && root.AuthorKind == "Learner" && root.RemovedAt == null &&
                                    root.CreatedAt >= beginning && root.CreatedAt < until && (!lessonId.HasValue || root.LessonId == lessonId) &&
                                    !comments.Any(reply => reply.ParentId == root.Id && reply.AuthorId == actor.Id && reply.RemovedAt == null)
                                group root by root.LessonId into grouped
                                select new { id = grouped.Key, count = grouped.Count() }).ToDictionaryAsync(row => row.id, row => row.count, ct);
        var assignments = await (from assignment in db.Set<AcademicAssignment>().AsNoTracking()
                                 join version in scoped on assignment.CourseVersionId equals version.Id
                                 where assignment.AuthorId == actor.Id && assignment.AssignedAt >= beginning && assignment.AssignedAt < until &&
                                     (!lessonId.HasValue || assignment.LessonId == lessonId)
                                 select assignment).ToArrayAsync(ct);
        var activity = await AssignmentActivityAsync(assignments, ct);
        var assignmentResults = assignments.Select(assignment => ProjectAssignment(assignment, activity, now)).ToArray();
        var assignmentStatuses = assignmentResults.GroupBy(row => row.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToArray();

        return new
        {
            first, last, courses, lessons,
            enrollments = enrollments.Length, learners = enrollments.Distinct().Count(),
            assignments = assignments.Length, assignmentStatuses,
            assignedPassed = assignmentResults.Count(row => row.Status is "OnTime" or "Late" && row.Passed == true),
            assignedFailed = assignmentResults.Count(row => row.Status is "OnTime" or "Late" && row.Passed == false),
            courseRows = selectedCourses.Where(course => !lessonId.HasValue || selectedLessons.Any(lesson => lesson.Id == lessonId && lesson.versionId == course.Id))
                .Select(course => new { course.Id, course.Title, course.Number, course.status,
                    enrollments = eligibleByCourse.GetValueOrDefault(course.Id), completed = graduated[course.Id].Count() }),
            rows = selectedLessons.Where(lesson => !lessonId.HasValue || lesson.Id == lessonId).Select(lesson => new
            {
                lesson.Id, lesson.Title, lesson.versionId, completed = completions.GetValueOrDefault(lesson.Id)?.completed ?? 0,
                passed = completions.GetValueOrDefault(lesson.Id)?.passed ?? 0, enrollments = eligibleByCourse.GetValueOrDefault(lesson.versionId),
                quizAttempts = quizzes.GetValueOrDefault(lesson.Id)?.total ?? 0, averageQuiz = quizzes.GetValueOrDefault(lesson.Id)?.average,
                unanswered = unanswered.GetValueOrDefault(lesson.Id),
            }),
        };
    }
}
