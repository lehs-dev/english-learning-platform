using EStudy.Application.SelfStudy;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Content.Materials;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Curricula;
using EStudy.Infrastructure.SelfStudy.History;
using EStudy.Infrastructure.SelfStudy.Vocabulary;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.SelfStudy.Dashboard;

internal sealed class StudyDashboardReader(
    StudyDbContext db,
    VocabularyBankQueries bank,
    StudyHistoryQueries history,
    CurriculumStudyQueries curriculum,
    StudyMaterialQueries materials
) : IStudyDashboardReader
{
    public async Task<StudyDashboardFacts> ReadAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var (words, saved) = await bank.SnapshotAsync(learner, ct);
        var learning = await db
            .LearningProfiles.AsNoTracking()
            .SingleOrDefaultAsync(row => row.UserId == learner, ct);
        var avatarRevision = await db.Set<LearnerAvatarRow>()
            .AsNoTracking()
            .Where(row => row.LearnerId == learner)
            .Select(row => (Guid?)row.Revision)
            .SingleOrDefaultAsync(ct);

        return new StudyDashboardFacts(
            words,
            saved,
            learning,
            avatarRevision,
            await RecentSessionsAsync(learner, ct),
            await CompletionsAsync(learner, ct),
            await CourseCompletionsAsync(learner, ct),
            await history.RecentAsync(learner, ct),
            await history.ReadModuleStatisticsAsync(learner, ct)
        );
    }

    public Task<long> ExperienceAsync(Guid learner, CancellationToken ct) =>
        db.Set<XpLedgerEntry>()
            .Where(entry => entry.LearnerId == learner)
            .SumAsync(entry => (long)entry.Delta, ct);

    public async Task<(
        StudyActivityDefinition[] Activities,
        StudyCurriculumProgress? Curriculum
    )> CatalogAsync(Guid learner, DateTimeOffset now, CancellationToken ct) =>
        (
            await materials.ActivitiesAsync(ct),
            await curriculum.CurriculumProgressAsync(learner, now, ct)
        );

    private async Task<SelfStudySession[]> RecentSessionsAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var data = await db.Set<SelfStudySessionRow>()
            .FromSqlInterpolated(
                $"""
                SELECT * FROM [academic].[Sessions]
                WHERE [LearnerId] = {learner} AND JSON_VALUE([Payload], '$.status') = N'InProgress'
                UNION ALL
                SELECT * FROM (
                    SELECT TOP (150) * FROM [academic].[Sessions]
                    WHERE [LearnerId] = {learner} AND JSON_VALUE([Payload], '$.status') = N'Completed'
                    ORDER BY [UpdatedAt] DESC, [Id]
                ) AS recent
                """
            )
            .AsNoTracking()
            .OrderByDescending(row => row.UpdatedAt)
            .ThenBy(row => row.Id)
            .ToListAsync(ct);
        return data.Select(x => DecodeSession(x.Payload)).ToArray();
    }

    private Task<List<StudyCompletionFact>> CompletionsAsync(
        Guid learner,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<StudyCompletionFact>(
                $"""
                SELECT JSON_VALUE([Payload], '$.activity.completionKey') AS [CompletionKey],
                    JSON_VALUE([Payload], '$.activity.module') AS [Module],
                    CONVERT(datetimeoffset, JSON_VALUE([Payload], '$.startedAt')) AS [StartedAt],
                    CONVERT(datetimeoffset, JSON_VALUE([Payload], '$.completedAt')) AS [CompletedAt],
                    COALESCE(TRY_CONVERT(bigint, JSON_VALUE([Payload], '$.pausedMilliseconds')), CONVERT(bigint, 0)) AS [PausedMilliseconds]
                FROM [academic].[Sessions]
                WHERE [LearnerId] = {learner} AND JSON_VALUE([Payload], '$.status') = N'Completed'
                """
            )
            .ToListAsync(ct);

    private Task<List<CourseCompletionFact>> CourseCompletionsAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var courseCompletions =
            from session in db.Sessions.AsNoTracking()
            join enrollment in db.Enrollments.AsNoTracking()
                on new
                {
                    Id = session.EnrollmentId,
                    session.CourseVersionId,
                } equals new { enrollment.Id, enrollment.CourseVersionId }
            where
                enrollment.UserId == learner
                && session.Status == SessionStatus.Completed
                && session.CompletedAt != null
                && session.Completion != null
            select session;
        return courseCompletions
            .Select(session => new CourseCompletionFact(
                session.EnrollmentId,
                session.LessonId,
                session.StartedAt,
                session.CompletedAt!.Value
            ))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CoursePlanLesson>> CourseLessonsAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var eligible =
            from enrollment in db.Enrollments.AsNoTracking()
            join version in db.CourseVersions.AsNoTracking()
                on enrollment.CourseVersionId equals version.Id
            where
                enrollment.UserId == learner
                && enrollment.Status != EnrollmentStatus.Withdrawn
                && version.Status == PublicationStatus.Published
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id)
            select enrollment;
        var lessons = await (
            from enrollment in eligible
            join lesson in db.Set<Lesson>().AsNoTracking()
                on enrollment.CourseVersionId equals EF.Property<Guid>(
                    lesson,
                    "CourseVersionId"
                )
            join section in db.Set<Section>().AsNoTracking()
                on lesson.SectionId equals section.Id
            orderby enrollment.EnrolledAt descending, enrollment.Id, section.Position, lesson.Position, lesson.Id
            select new
            {
                EnrollmentId = enrollment.Id,
                enrollment.CourseVersionId,
                LessonId = lesson.Id,
                lesson.Title,
            }
        ).ToListAsync(ct);
        var openSessions = await (
            from enrollment in eligible
            join session in db.Sessions.AsNoTracking()
                on new
                {
                    EnrollmentId = enrollment.Id,
                    enrollment.CourseVersionId,
                } equals new { session.EnrollmentId, session.CourseVersionId }
            where
                session.EndedAt == null
                && (
                    session.Status == SessionStatus.Active
                    || session.Status == SessionStatus.Paused
                )
            let required = session.Activities.Where(item =>
                item.Required || item.RequiresAcknowledgment
            )
            select new
            {
                session.Id,
                session.EnrollmentId,
                session.LessonId,
                Total = required.Count(),
                Remaining = required.Count(item =>
                    item.AcknowledgedAt == null
                    && !session.AnswerSubmissions.Any(answer =>
                        answer.ExerciseId == item.ExerciseId
                    )
                ),
            }
        ).ToDictionaryAsync(row => (row.EnrollmentId, row.LessonId), ct);

        return lessons
            .Select(lesson =>
            {
                var open = openSessions.GetValueOrDefault(
                    (lesson.EnrollmentId, lesson.LessonId)
                );
                return new CoursePlanLesson(
                    lesson.EnrollmentId,
                    lesson.CourseVersionId,
                    lesson.LessonId,
                    lesson.Title,
                    open?.Id,
                    open?.Total ?? 0,
                    open?.Remaining ?? 0
                );
            })
            .ToArray();
    }
}
