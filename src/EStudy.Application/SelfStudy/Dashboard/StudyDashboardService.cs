using EStudy.Application.SelfStudy.Profiles;
using EStudy.Domain.Retention;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;
using static EStudy.Application.SelfStudy.StudySessionProjection;
using static EStudy.Domain.SelfStudy.StudyCalendar;

namespace EStudy.Application.SelfStudy;

public sealed class StudyDashboardService(
    ILearnerStudyProfileStore profiles,
    IStudyDashboardReader reader,
    TimeProvider clock
)
{
    public async Task<StudyDashboard> ReadAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var profile = await profiles.LoadAsync(learner, ct);
        var facts = await reader.ReadAsync(learner, ct);
        var preferences = LearnerStudyProfilePolicy.DashboardPreferences(
            profile.Preferences,
            facts.Learning
        );
        var now = clock.GetUtcNow();
        var today = Day(now);
        var lessons = await reader.CourseLessonsAsync(learner, ct);
        var progress = StudyPlanProgress.Calculate(
            today,
            facts.Sessions,
            facts.Completed,
            facts.CourseCompletions,
            lessons
        );
        var time = StudyTimeByDay(facts.Completed, facts.CourseCompletions);
        var streak = Streak(
            today,
            profile.CheckIns.Concat(time.Select(group => group.Key))
        );
        var xp = await reader.ExperienceAsync(learner, ct);
        var (available, curriculum) = await reader.CatalogAsync(
            learner,
            now,
            ct
        );
        return new StudyDashboard(
            Preferences: preferences,
            AvatarRevision: facts.AvatarRevision,
            TimeZoneId: facts.Learning?.TimeZoneId ?? "Asia/Ho_Chi_Minh",
            Xp: xp,
            Streak: streak,
            Day: profile.CheckIns.Contains(today)
                ? today.ToString("yyyy-MM-dd")
                : "",
            Done: progress.Done,
            Saved: facts.Saved.Select(pair => pair.Word.En),
            SavedWords: facts.Saved.Select(pair => pair.Word),
            Srs: facts.Saved.ToDictionary(
                pair => pair.Word.En,
                pair => CardProgress(pair.Card)
            ),
            CustomSets: profile.Sets,
            DictionaryHistory: profile.DictionaryHistory,
            DailyPlan: DailyPlan(
                available,
                facts.Words,
                preferences.Level,
                preferences.Minutes,
                progress.Done,
                progress.TodayDone,
                progress.Active,
                progress.CourseTasks
            ),
            TodayDone: progress.TodayDone,
            History: facts.History,
            ModuleStatistics: facts.ModuleStatistics,
            CalculatedAt: now,
            DurationSeconds: time.SelectMany(day => day).Sum(),
            WeeklyActivity: WeeklyActivity(today, time, profile.CheckIns),
            ModuleProgress: ModuleProgress(
                available,
                progress.Done,
                CompletedVocabularySets(facts.Completed)
            ),
            DueWords: facts.Saved.Count(pair => pair.Card.DueAt <= now),
            Curriculum: curriculum,
            Sessions: facts.Sessions.Select(Project)
        );
    }

    private static SavedCardProgress CardProgress(LearnerVocabulary card) =>
        new(
            card.Stage,
            card.DueAt,
            card.DueAt.ToOffset(StudyOffset).ToString("dd/MM HH:mm")
        );

    private static int CompletedVocabularySets(
        IEnumerable<StudyCompletionFact> completed
    ) =>
        completed
            .Where(completion =>
                completion.Module == "Vocabulary"
                && completion.CompletionKey != "tu-vung/review"
            )
            .Select(completion => completion.CompletionKey)
            .Distinct(StringComparer.Ordinal)
            .Count();

    private static IEnumerable<WeeklyStudyActivity> WeeklyActivity(
        DateOnly today,
        ILookup<DateOnly, long> time,
        DateOnly[] checkIns
    ) =>
        Enumerable
            .Range(0, 7)
            .Select(i => today.AddDays(i - 6))
            .Select(date => new WeeklyStudyActivity(
                date,
                time[date].Count(),
                time[date].Sum(),
                checkIns.Contains(date)
            ));

    private static ILookup<DateOnly, long> StudyTimeByDay(
        IEnumerable<StudyCompletionFact> completed,
        IEnumerable<CourseCompletionFact> courseTimes
    ) =>
        completed
            .Select(session =>
                (
                    session.CompletedAt,
                    Seconds: DurationSeconds(
                        session.StartedAt,
                        session.CompletedAt,
                        session.PausedMilliseconds
                    )
                )
            )
            .Concat(
                courseTimes.Select(session =>
                    (
                        session.CompletedAt,
                        Seconds: DurationSeconds(
                            session.StartedAt,
                            session.CompletedAt
                        )
                    )
                )
            )
            .ToLookup(
                session => Day(session.CompletedAt),
                session => session.Seconds
            );
}
