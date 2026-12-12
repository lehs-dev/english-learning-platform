using EStudy.Domain.Learning;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Persistence;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.SelfStudy.Dashboard;

internal static class StudyActivityQueries
{
    internal static async Task<StudyActivity[]> SelfStudyActivityAsync(
        StudyDbContext context,
        DateTimeOffset since,
        Guid[]? learnerIds,
        CancellationToken ct
    )
    {
        var query = context
            .Set<SelfStudySessionRow>()
            .AsNoTracking()
            .Where(row => row.UpdatedAt >= since);
        if (learnerIds is not null)
            query = query.Where(row => learnerIds.Contains(row.LearnerId));
        var rows = await query
            .Select(row => new
            {
                row.LearnerId,
                row.Payload,
                row.UpdatedAt,
            })
            .ToListAsync(ct);
        return rows.Select(row =>
            {
                var state = Decode<SelfStudySession>(row.Payload);
                return new StudyActivity(
                    state.Id,
                    row.LearnerId,
                    state.Activity.Title,
                    state.Activity.Module,
                    state.Status,
                    row.UpdatedAt,
                    state.CompletedAt,
                    state.CompletedAt.HasValue ? state.Grade().Percent : null,
                    state.Activity.Id,
                    state.IsRetry,
                    state.StartedAt
                );
            })
            .ToArray();
    }

    internal static Task<List<StudyActivity>> CourseActivityAsync(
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
                    : session.Completion.ScorePercent,
                null,
                false
            );
        return query.ToListAsync(ct);
    }
}
