using EStudy.Infrastructure.AcademicDemo.Contracts;
using static EStudy.Infrastructure.AcademicDemo.StudyCalendar;

namespace EStudy.Infrastructure.AcademicDemo;

internal sealed class StudyFixtures(
    StudyProfiles profiles,
    StudySessions sessions,
    StudyCurriculum curriculum,
    AcademicCatalog catalog
)
{
    internal async Task SeedPracticeAsync(
        Guid learner,
        Guid id,
        CatalogActivity activity,
        DateTimeOffset at,
        int minutes,
        int wrongAnswers,
        bool completed,
        CancellationToken ct
    )
    {
        var state = new StudySessionState(
            id,
            activity,
            "Study",
            at.AddMinutes(-minutes)
        );
        var count = completed
            ? activity.Items.Length
            : Math.Min(1, activity.Items.Length - 1);
        for (var i = 0; i < count; i++)
        {
            var item = activity.Items[i];
            var correct =
                item.Type == "confirm"
                    ? "confirmed"
                    : item.Correct ?? item.Accepted?.FirstOrDefault() ?? "";
            var answer =
                item.Type != "confirm" && i < wrongAnswers
                    ? item.Options?.FirstOrDefault(option => option != correct)
                        ?? "I am still learning."
                    : correct;
            var answeredAt =
                state.StartedAt
                + (at - state.StartedAt) * ((i + 1d) / (count + 1));
            state.Answers[item.Id] = StudyAnswer.Evaluate(
                item,
                answer,
                false,
                false,
                answeredAt
            );
        }
        if (completed)
            state.Complete(at);
        await sessions.InsertAsync(learner, state, at, ct);
    }

    internal async Task SeedStudyBankAsync(
        Guid learner,
        DateTimeOffset now,
        int index,
        CancellationToken ct
    )
    {
        var (row, profile) = await profiles.LoadAsync(learner, ct);
        if (!profile.BankMigrated && profile.Bank.Count == 0)
        {
            var words = catalog
                .Words.Values.Where(word =>
                    word.Level == profile.Preferences.Level
                )
                .OrderBy(word => word.En, StringComparer.Ordinal)
                .Skip(index % 3)
                .Take(4 + index % 4)
                .ToArray();
            foreach (var word in words)
                profile.Bank.Add(word.Id, new(0, now.AddDays(-1 - index % 10)));
        }
        if (profile.CheckIns.Length == 0)
            profile.CheckIns =
            [
                Day(now.AddDays(-1 - index % 3)),
                Day(now.AddDays(-8 - index % 5)),
            ];
        profiles.Save(learner, row, profile);
    }

    internal async Task SeedCurriculumVocabularyAsync(
        Guid learner,
        Guid group,
        Guid session,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        var input = new StartInput(
            StudyCurriculum.CurriculumVocabularyPrefix + group.ToString("D"),
            "meaning",
            "Study",
            false,
            null,
            null
        );
        var activity = await curriculum.CurriculumVocabularyActivityAsync(
            learner,
            input,
            ct
        );
        await SeedPracticeAsync(learner, session, activity, at, 4, 0, true, ct);
    }
}
