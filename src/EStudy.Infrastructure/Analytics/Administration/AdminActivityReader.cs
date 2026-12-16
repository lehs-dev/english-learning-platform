using EStudy.Application.Analytics;
using EStudy.Application.Analytics.Administration;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Discussions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Administration;

internal sealed class AdminActivityReader(StudyDbContext db)
    : IAdminActivityReader
{
    public async Task<AdminActivityEvents> EventsAsync(
        DateTimeOffset from,
        DateTimeOffset until,
        CancellationToken ct
    )
    {
        var enrollments = await db
            .Enrollments.AsNoTracking()
            .Where(row => row.EnrolledAt >= from && row.EnrolledAt < until)
            .Select(row => ValueTuple.Create(row.UserId, row.EnrolledAt))
            .ToArrayAsync(ct);
        var selfStudy = await db
            .Database.SqlQuery<DateTimeOffset>(
                $"""
                SELECT CONVERT(datetimeoffset, JSON_VALUE([Payload], '$.completedAt')) AS [Value]
                FROM [academic].[Sessions]
                WHERE [UpdatedAt] >= {from}
                AND JSON_VALUE([Payload], '$.completedAt') IS NOT NULL
                """
            )
            .Where(completed => completed >= from && completed < until)
            .ToArrayAsync(ct);
        var guided = await db
            .Sessions.AsNoTracking()
            .Where(session =>
                session.StartedAt < until
                && session.CompletedAt >= from
                && session.CompletedAt < until
            )
            .Select(session => session.CompletedAt!.Value)
            .ToArrayAsync(ct);
        var quiz = await db.Set<AnswerSubmission>()
            .AsNoTracking()
            .Where(attempt =>
                attempt.EvaluatorVersion == QuizExercise.Version
                && attempt.OccurredAt >= from
                && attempt.OccurredAt < until
            )
            .Select(attempt => attempt.OccurredAt)
            .ToArrayAsync(ct);
        var discussionReports = await db.Set<DiscussionReportRow>()
            .AsNoTracking()
            .Where(report =>
                report.CreatedAt >= from && report.CreatedAt < until
            )
            .Select(report => report.CreatedAt)
            .ToArrayAsync(ct);
        return new(enrollments, selfStudy, guided, quiz, discussionReports);
    }

    public Task<AccountStatusCount[]> AccountsAsync(
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        (
            from account in db.AccountStates.AsNoTracking()
            join user in db.Users.AsNoTracking()
                on account.UserId equals user.Id
            let state = account.IsSuspended ? "Disabled"
            : user.LockoutEnabled && user.LockoutEnd > now ? "Locked"
            : account.ActivationState
            group account by new { account.AccountKind, state } into grouped
            select new AccountStatusCount(
                grouped.Key.AccountKind,
                grouped.Key.state,
                grouped.Count()
            )
        ).ToArrayAsync(ct);

    public Task<StatusCount[]> CoursesAsync(CancellationToken ct) =>
        db
            .CourseVersions.AsNoTracking()
            .GroupBy(version => version.Status)
            .Select(group => new StatusCount(
                group.Key.ToString(),
                group.Count()
            ))
            .ToArrayAsync(ct);

    public async Task<TeacherCourseTotals[]> TeacherCoursesAsync(
        CancellationToken ct
    )
    {
        var versions = db.CourseVersions.AsNoTracking();
        var activePublications = await versions
            .Where(version =>
                version.ArchivedAt == null
                && db.Set<PublicationWindow>()
                    .Any(window =>
                        window.CourseVersionId == version.Id
                        && window.EndedAt == null
                    )
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id)
            )
            .GroupBy(version => version.AuthorId)
            .Select(group => new { id = group.Key, count = group.Count() })
            .ToDictionaryAsync(row => row.id, row => row.count, ct);
        var byTeacher = await versions
            .GroupBy(version => version.AuthorId)
            .Select(group => new
            {
                id = group.Key,
                teacher = db
                    .AccountStates.Where(row => row.UserId == group.Key)
                    .Select(row => row.DisplayName)
                    .FirstOrDefault(),
                courses = group
                    .Select(version => version.CourseId)
                    .Distinct()
                    .Count(),
                versions = group.Count(),
            })
            .OrderByDescending(row => row.versions)
            .ThenBy(row => row.id)
            .ToArrayAsync(ct);
        return byTeacher
            .Select(row => new TeacherCourseTotals(
                row.id,
                row.teacher,
                row.courses,
                row.versions,
                activePublications.GetValueOrDefault(row.id)
            ))
            .ToArray();
    }
}
