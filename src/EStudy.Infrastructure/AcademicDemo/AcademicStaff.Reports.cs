using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStaff
{
    public async Task<object> TeacherReportAsync(Actor actor, DateOnly? start, DateOnly? end,
        Guid? courseVersionId, Guid? lessonId, CancellationToken ct)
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
        if (courseVersionId.HasValue && !courses.Any(course => course.Id == courseVersionId)) throw AcademicStudy.Missing();
        var scoped = courseVersionId.HasValue ? versions.Where(version => version.Id == courseVersionId) : versions;
        var lessons = await (from version in versions
                             from lesson in version.Lessons
                             orderby version.Title, version.Number descending, lesson.Position, lesson.Id
                             select new { lesson.Id, lesson.Title, versionId = version.Id }).ToArrayAsync(ct);
        var selectedLessons = lessons.Where(lesson => !courseVersionId.HasValue || lesson.versionId == courseVersionId);
        if (lessonId.HasValue && !selectedLessons.Any(lesson => lesson.Id == lessonId)) throw AcademicStudy.Missing();

        var scopedEnrollments = from enrollment in db.Enrollments.AsNoTracking()
                                join version in scoped on enrollment.CourseVersionId equals version.Id
                                where enrollment.Status != EnrollmentStatus.Withdrawn
                                select enrollment;
        var enrollments = await scopedEnrollments.Where(enrollment => enrollment.EnrolledAt >= beginning && enrollment.EnrolledAt < until)
            .Select(enrollment => enrollment.UserId).ToArrayAsync(ct);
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
        var assignmentStatuses = assignments.Select(assignment => ProjectAssignment(assignment, activity, now))
            .GroupBy(row => row.Status).Select(group => new { Status = group.Key, Count = group.Count() }).ToArray();

        return new
        {
            first, last, courses, lessons,
            enrollments = enrollments.Length, learners = enrollments.Distinct().Count(),
            assignments = assignments.Length, assignmentStatuses,
            rows = selectedLessons.Where(lesson => !lessonId.HasValue || lesson.Id == lessonId).Select(lesson => new
            {
                lesson.Id, lesson.Title, lesson.versionId, completed = completions.GetValueOrDefault(lesson.Id)?.completed ?? 0,
                passed = completions.GetValueOrDefault(lesson.Id)?.passed ?? 0,
                quizAttempts = quizzes.GetValueOrDefault(lesson.Id)?.total ?? 0, averageQuiz = quizzes.GetValueOrDefault(lesson.Id)?.average,
                unanswered = unanswered.GetValueOrDefault(lesson.Id),
            }),
        };
    }
}
