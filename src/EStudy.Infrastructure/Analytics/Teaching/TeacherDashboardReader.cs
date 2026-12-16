using EStudy.Application.Analytics;
using EStudy.Application.Analytics.Teaching;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Analytics.Shared;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Site;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Teaching;

internal sealed class TeacherDashboardReader(
    StudyDbContext db,
    SiteQueries site
) : ITeacherDashboardReader
{
    public async Task<TeacherRosterEntry[]> RosterAsync(
        Guid teacher,
        CancellationToken ct
    )
    {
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
        var firstCompletions = await TeachingActivity
            .FirstCompletions(
                db,
                db.Enrollments.AsNoTracking()
                    .Where(enrollment => enrollmentIds.Contains(enrollment.Id))
            )
            .ToArrayAsync(ct);
        var completedByEnrollment = firstCompletions.ToLookup(row =>
            row.EnrollmentId
        );
        var quizScores = await (
            from attempt in db.Set<AnswerSubmission>().AsNoTracking()
            join session in db.Sessions.AsNoTracking().WithVisibleScores()
                on attempt.SessionId equals session.Id
            where
                enrollmentIds.Contains(session.EnrollmentId)
                && attempt.EvaluatorVersion == QuizExercise.Version
            group attempt by session.EnrollmentId into grouped
            select new
            {
                id = grouped.Key,
                score = grouped.Max(attempt =>
                    100m * attempt.EarnedPoints / attempt.MaxPoints
                ),
            }
        ).ToDictionaryAsync(row => row.id, row => row.score, ct);
        return enrollmentRows
            .Select(row =>
            {
                var completions = completedByEnrollment[row.Id];
                var completedLessons = completions.Count();
                return new TeacherRosterEntry(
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
                    LessonCompletion.CourseCompletedAt(
                        completions,
                        row.totalLessons
                    ),
                    quizScores.TryGetValue(row.Id, out var score)
                        ? score
                        : (decimal?)null
                );
            })
            .ToArray();
    }

    public Task<LevelCount[]> LevelsAsync(
        Guid[] learnerIds,
        CancellationToken ct
    ) =>
        db
            .LearningProfiles.AsNoTracking()
            .Where(row => learnerIds.Contains(row.UserId))
            .GroupBy(row => row.Level)
            .Select(group => new LevelCount(
                group.Key.ToString(),
                group.Count()
            ))
            .ToArrayAsync(ct);

    public Task<StudyActivity[]> RecentAsync(
        Guid teacher,
        DateTimeOffset since,
        CancellationToken ct
    ) => StudyActivityQueries.CourseActivityAsync(db, since, teacher, ct);

    public async Task<(int Total, int Published)> CourseCountsAsync(
        Guid teacher,
        CancellationToken ct
    ) =>
        (
            await db.CourseVersions.CountAsync(
                version => version.AuthorId == teacher,
                ct
            ),
            await site.PublishedCourses.CountAsync(
                version => version.AuthorId == teacher,
                ct
            )
        );
}
