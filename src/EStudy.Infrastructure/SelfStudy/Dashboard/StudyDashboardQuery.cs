using EStudy.Application.Content;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Content.Materials;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Catalog;
using EStudy.Infrastructure.SelfStudy.Curricula;
using EStudy.Infrastructure.SelfStudy.History;
using EStudy.Infrastructure.SelfStudy.Persistence;
using EStudy.Infrastructure.SelfStudy.Profiles;
using EStudy.Infrastructure.SelfStudy.Vocabulary;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;
using static EStudy.Application.SelfStudy.StudySessionProjection;
using static EStudy.Domain.SelfStudy.StudyCalendar;
using static EStudy.Infrastructure.SelfStudy.Catalog.EmbeddedStudyCatalog;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.SelfStudy.Dashboard;

public sealed class StudyDashboardQuery(
    StudyDbContext db,
    LearnerStudyProfileStore profiles,
    VocabularyBankQueries bank,
    StudyHistoryQueries historyReader,
    CurriculumStudyQueries curriculumReader,
    StudyMaterialQueries materials,
    TimeProvider clock
) : IStudyDashboardQuery
{
    public async Task<object> DashboardAsync(Guid learner, CancellationToken ct)
    {
        var (_, profile) = await profiles.LoadRowAsync(learner, ct);
        var (words, savedBank) = await bank.SnapshotAsync(learner, ct);
        var learning = await db
            .LearningProfiles.AsNoTracking()
            .SingleOrDefaultAsync(row => row.UserId == learner, ct);
        var avatarRevision = await db.Set<LearnerAvatarRow>()
            .AsNoTracking()
            .Where(row => row.LearnerId == learner)
            .Select(row => (Guid?)row.Revision)
            .SingleOrDefaultAsync(ct);
        var preferences = LearnerStudyProfilePolicy.DashboardPreferences(
            profile.Preferences,
            learning
        );
        var sessions = await RecentSessionsAsync(learner, ct);
        var completed = await CompletionsAsync(learner, ct);
        var courseTimes = await CourseCompletionsAsync(learner, ct);
        var history = await historyReader.RecentAsync(learner, ct);
        var moduleStatistics = await historyReader.ReadModuleStatisticsAsync(
            learner,
            ct
        );
        var now = clock.GetUtcNow();
        var today = Day(now);
        var done = completed
            .Select(s => s.CompletionKey)
            .ToHashSet(StringComparer.Ordinal);
        var todayDone = completed
            .Where(s => Day(s.CompletedAt) == today)
            .Select(s => s.CompletionKey)
            .ToHashSet(StringComparer.Ordinal);
        var active = sessions
            .Where(session =>
                session.Status == "InProgress" && !session.IsRetry
            )
            .GroupBy(
                session => session.Activity.CompletionKey,
                StringComparer.Ordinal
            )
            .ToDictionary(
                group => group.Key,
                group =>
                    group.Min(session =>
                        1m
                        - (decimal)session.Answers.Count
                            / session.Activity.Items.Length
                    ),
                StringComparer.Ordinal
            );
        var lastCourseCompletions = courseTimes
            .GroupBy(session => (session.EnrollmentId, session.LessonId))
            .ToDictionary(
                group => group.Key,
                group => group.Max(session => session.CompletedAt)
            );
        var courseTasks = await CoursePlanAsync(
            learner,
            today,
            lastCourseCompletions,
            todayDone,
            active,
            ct
        );
        var time = completed
            .Select(s =>
                (
                    s.CompletedAt,
                    Seconds: DurationSeconds(
                        s.StartedAt,
                        s.CompletedAt,
                        s.PausedMilliseconds
                    )
                )
            )
            .Concat(
                courseTimes.Select(s =>
                    (
                        s.CompletedAt,
                        Seconds: DurationSeconds(s.StartedAt, s.CompletedAt)
                    )
                )
            )
            .ToLookup(s => Day(s.CompletedAt), s => s.Seconds);
        var streak = Streak(
            today,
            profile.CheckIns.Concat(time.Select(group => group.Key))
        );
        var xp = await db.Set<XpLedgerEntry>()
            .Where(x => x.LearnerId == learner)
            .SumAsync(x => (long)x.Delta, ct);
        var available = await materials.ActivitiesAsync(ct);
        return new
        {
            preferences,
            avatarRevision,
            timeZoneId = learning?.TimeZoneId ?? "Asia/Ho_Chi_Minh",
            xp,
            streak,
            day = profile.CheckIns.Contains(today)
                ? today.ToString("yyyy-MM-dd")
                : "",
            done,
            saved = savedBank.Select(pair => pair.Word.En),
            savedWords = savedBank.Select(pair => pair.Word),
            srs = savedBank.ToDictionary(
                pair => pair.Word.En,
                pair => new
                {
                    pair.Card.Stage,
                    pair.Card.DueAt,
                    due = pair
                        .Card.DueAt.ToOffset(StudyOffset)
                        .ToString("dd/MM HH:mm"),
                }
            ),
            customSets = profile.Sets,
            profile.DictionaryHistory,
            dailyPlan = DailyPlan(
                available,
                words,
                preferences.Level,
                preferences.Minutes,
                done,
                todayDone,
                active,
                courseTasks
            ),
            todayDone,
            history,
            moduleStatistics,
            calculatedAt = now,
            durationSeconds = time.SelectMany(day => day).Sum(),
            weeklyActivity = Enumerable
                .Range(0, 7)
                .Select(i => today.AddDays(i - 6))
                .Select(date => new
                {
                    date,
                    sessions = time[date].Count(),
                    durationSeconds = time[date].Sum(),
                    checkedIn = profile.CheckIns.Contains(date),
                }),
            moduleProgress = ModuleProgress(
                available,
                done,
                completed
                    .Where(s =>
                        s.Module == "Vocabulary"
                        && s.CompletionKey != "tu-vung/review"
                    )
                    .Select(s => s.CompletionKey)
                    .Distinct(StringComparer.Ordinal)
                    .Count()
            ),
            dueWords = savedBank.Count(pair => pair.Card.DueAt <= now),
            curriculum = await curriculumReader.CurriculumProgressAsync(
                learner,
                now,
                ct
            ),
            sessions = sessions.Select(Project),
        };
    }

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
        return data.Select(x => Decode<SelfStudySession>(x.Payload)).ToArray();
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

    private async Task<IReadOnlyList<StudyPlanItem>> CoursePlanAsync(
        Guid learner,
        DateOnly today,
        IReadOnlyDictionary<
            (Guid EnrollmentId, Guid LessonId),
            DateTimeOffset
        > lastCompletions,
        HashSet<string> todayDone,
        Dictionary<string, decimal> active,
        CancellationToken ct
    )
    {
        const int defaultMinutes = CoursePreview.DefaultLessonMinutes;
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

        var tasks = new List<StudyPlanItem>();
        var suggested = new HashSet<Guid>();
        foreach (var lesson in lessons)
        {
            var path =
                $"khoa-hoc/{lesson.CourseVersionId:D}/{lesson.LessonId:D}";
            var lessonKey = (lesson.EnrollmentId, lesson.LessonId);
            var taskKey =
                $"course-lesson:{lesson.EnrollmentId:D}:{lesson.LessonId:D}";
            var hasCompletion = lastCompletions.TryGetValue(
                lessonKey,
                out var completedAt
            );
            if (hasCompletion && Day(completedAt) == today)
                todayDone.Add(taskKey);
            else if (openSessions.TryGetValue(lessonKey, out var open))
            {
                path += $"/{open.Id:D}";
                active[taskKey] =
                    open.Total == 0 ? 1m : (decimal)open.Remaining / open.Total;
            }
            else if (hasCompletion || !suggested.Add(lesson.EnrollmentId))
                continue;
            tasks.Add(
                new StudyPlanItem(
                    "Bài trong khóa học",
                    lesson.Title,
                    path,
                    defaultMinutes,
                    taskKey
                )
            );
        }
        return tasks;
    }
}
