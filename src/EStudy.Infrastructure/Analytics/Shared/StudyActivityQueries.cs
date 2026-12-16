using EStudy.Application.Analytics;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.Analytics.Shared;

internal static class StudyActivityQueries
{
    internal static async Task<StudyActivity[]> SelfStudyActivityAsync(
        StudyDbContext context,
        DateTimeOffset since,
        CancellationToken ct
    )
    {
        var rows = await context
            .Set<SelfStudySessionRow>()
            .AsNoTracking()
            .Where(row => row.UpdatedAt >= since)
            .Select(row => new
            {
                row.LearnerId,
                row.Payload,
                row.UpdatedAt,
            })
            .ToListAsync(ct);
        return rows.Select(row =>
            {
                var state = DecodeSession(row.Payload);
                return new StudyActivity(
                    state.Id,
                    row.LearnerId,
                    state.Title,
                    state.Module,
                    state.Status,
                    row.UpdatedAt,
                    state.CompletedAt,
                    state.CompletedAt.HasValue ? state.Grade().Percent : null
                );
            })
            .ToArray();
    }

    internal static Task<StudyActivity[]> CourseActivityAsync(
        StudyDbContext context,
        DateTimeOffset since,
        Guid? teacher,
        CancellationToken ct
    )
    {
        var courses = context.CourseVersions.AsNoTracking();
        if (teacher.HasValue)
            courses = courses.Where(course => course.AuthorId == teacher.Value);
        var query =
            from session in context.Sessions.AsNoTracking()
            join enrollment in context.Enrollments.AsNoTracking()
                on session.EnrollmentId equals enrollment.Id
            join course in courses on session.CourseVersionId equals course.Id
            where
                session.UpdatedAt >= since
                && (
                    teacher == null
                    || enrollment.Status != EnrollmentStatus.Withdrawn
                )
            select new StudyActivity(
                session.Id,
                enrollment.UserId,
                session.LessonTitle,
                "Course",
                session.Status.ToString(),
                session.UpdatedAt,
                session.CompletedAt,
                session.Completion == null
                    ? null
                    : session.Completion.ScorePercent
            );
        return query.ToArrayAsync(ct);
    }
}
