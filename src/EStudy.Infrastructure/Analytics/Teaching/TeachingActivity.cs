using EStudy.Application.Analytics.Teaching;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Teaching;

internal static class TeachingActivity
{
    internal static IQueryable<LessonCompletion> FirstCompletions(
        StudyDbContext db,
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

    internal static IQueryable<Session> WithVisibleScores(
        this IQueryable<Session> sessions
    ) =>
        sessions.Where(session =>
            session.Mode != SessionMode.Test
            || session.Status == SessionStatus.Completed
        );
}
