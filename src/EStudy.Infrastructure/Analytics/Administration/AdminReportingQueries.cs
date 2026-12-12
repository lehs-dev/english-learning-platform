using EStudy.Application.Analytics.Administration;
using EStudy.Application.Common;
using EStudy.Application.SelfStudy;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Discussions;
using EStudy.Infrastructure.SelfStudy.Dashboard;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Administration;

public sealed class AdminReportingQueries(StudyDbContext db, TimeProvider clock)
    : IAdministrationReports
{
    private static readonly TimeSpan Vietnam = TimeSpan.FromHours(7);
    private const int PageSize = 20;

    public async Task<object> ReadAuditAsync(
        string? action,
        Guid? targetId,
        DateOnly? day,
        int page,
        CancellationToken ct
    )
    {
        var query = db.Set<GovernanceAuditLog>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(action))
        {
            var prefix = action.Trim();
            if (prefix.Length > 96)
                throw SelfStudyErrors.Invalid("Tên hành động quá dài.");
            query = query.Where(row => row.Action.StartsWith(prefix));
        }
        if (targetId.HasValue)
            query = query.Where(row => row.TargetId == targetId);
        if (day.HasValue)
        {
            if (day.Value.Year is < 2000 or > 2100)
                throw SelfStudyErrors.Invalid(
                    "Ngày tra cứu nằm ngoài phạm vi hỗ trợ."
                );
            var from = AtStart(day.Value);
            var through = from.AddDays(1);
            query = query.Where(row =>
                row.OccurredAt >= from && row.OccurredAt < through
            );
        }
        page = Math.Clamp(page, 1, 1000);
        var audits = await query
            .OrderByDescending(row => row.OccurredAt)
            .ThenBy(row => row.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize + 1)
            .Select(row => new
            {
                row.Id,
                row.ActorId,
                row.TargetId,
                row.TargetType,
                row.Action,
                row.OccurredAt,
                row.Outcome,
                details = row.Action.StartsWith("academic.")
                || row.Action.StartsWith("discussions.")
                || row.Action.StartsWith("teachers.application.")
                || row.Action.StartsWith("teachers.profile.")
                || row.Action == "teachers.activation.reissue"
                || row.Action.StartsWith("content.")
                    ? row.SafeDetails
                    : null,
            })
            .ToArrayAsync(ct);
        return new
        {
            page,
            hasMore = audits.Length > PageSize,
            items = audits.Take(PageSize),
        };
    }

    public async Task<object> AnalyticsAsync(int days, CancellationToken ct)
    {
        if (days is not (7 or 30))
            throw new UseCaseException(
                400,
                "academic.analytics_window",
                "Chọn khoảng 7 hoặc 30 ngày."
            );
        var now = clock.GetUtcNow();
        var today = LocalDay(now);
        var first = today.AddDays(1 - days);
        var from = AtStart(first);
        var through = AtStart(today.AddDays(1));
        var enrollments = await db
            .Enrollments.AsNoTracking()
            .Where(row => row.EnrolledAt >= from && row.EnrolledAt < through)
            .Select(row => new { row.UserId, row.EnrolledAt })
            .ToArrayAsync(ct);
        var self = await StudyActivityQueries.SelfStudyActivityAsync(
            db,
            from,
            null,
            ct
        );
        var guided = await db
            .Sessions.AsNoTracking()
            .Where(session =>
                session.StartedAt < through
                && (session.StartedAt >= from || session.CompletedAt >= from)
            )
            .Select(session => new { session.StartedAt, session.CompletedAt })
            .ToArrayAsync(ct);
        var quiz = await db.Set<AnswerSubmission>()
            .AsNoTracking()
            .Where(attempt =>
                attempt.EvaluatorVersion == QuizExercise.Version
                && attempt.OccurredAt >= from
                && attempt.OccurredAt < through
            )
            .Select(attempt => attempt.OccurredAt)
            .ToArrayAsync(ct);
        var discussionReports = await db.Set<DiscussionReportRow>()
            .AsNoTracking()
            .Where(report =>
                report.CreatedAt >= from && report.CreatedAt < through
            )
            .Select(report => report.CreatedAt)
            .ToArrayAsync(ct);
        var accounts = await (
            from account in db.AccountStates.AsNoTracking()
            join user in db.Users.AsNoTracking()
                on account.UserId equals user.Id
            let state = account.IsSuspended ? "Disabled"
            : user.LockoutEnabled && user.LockoutEnd > now ? "Locked"
            : account.ActivationState
            group account by new { account.AccountKind, state } into grouped
            select new
            {
                kind = grouped.Key.AccountKind,
                status = grouped.Key.state,
                count = grouped.Count(),
            }
        ).ToArrayAsync(ct);
        var courses = await db
            .CourseVersions.AsNoTracking()
            .GroupBy(version => version.Status)
            .Select(group => new
            {
                status = group.Key.ToString(),
                count = group.Count(),
            })
            .ToArrayAsync(ct);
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
        var teacherCourses = byTeacher.Select(row => new
        {
            row.id,
            row.teacher,
            row.courses,
            row.versions,
            published = activePublications.GetValueOrDefault(row.id),
        });
        var enrollmentDays = enrollments.ToLookup(row =>
            LocalDay(row.EnrolledAt)
        );
        var selfDays = self.Where(row => row.CompletedAt.HasValue)
            .ToLookup(row => LocalDay(row.CompletedAt!.Value));
        var guidedDays = guided
            .Where(row => row.CompletedAt.HasValue)
            .ToLookup(row => LocalDay(row.CompletedAt!.Value));
        var quizDays = quiz.ToLookup(LocalDay);
        var reportDays = discussionReports.ToLookup(LocalDay);
        var timeline = Enumerable
            .Range(0, days)
            .Select(index => first.AddDays(index))
            .Select(day => new
            {
                day,
                enrollments = enrollmentDays[day].Count(),
                selfStudyCompletions = selfDays[day].Count(),
                guidedCompletions = guidedDays[day].Count(),
                quizAttempts = quizDays[day].Count(),
                discussionReports = reportDays[day].Count(),
            })
            .ToArray();
        return new
        {
            accounts,
            courses,
            teacherCourses,
            timeline,
            distinctLearners = enrollments
                .Select(row => row.UserId)
                .Distinct()
                .Count(),
        };
    }

    private static DateOnly LocalDay(DateTimeOffset value) =>
        DateOnly.FromDateTime(value.ToOffset(Vietnam).DateTime);

    private static DateTimeOffset AtStart(DateOnly day) =>
        new(day.ToDateTime(TimeOnly.MinValue), Vietnam);
}
