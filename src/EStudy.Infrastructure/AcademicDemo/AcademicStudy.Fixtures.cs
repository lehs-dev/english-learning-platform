using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStudy
{
    internal async Task SeedPracticeAsync(Guid learner, Guid id, Activity activity, DateTimeOffset at,
        int minutes, int wrongAnswers, bool completed, CancellationToken ct)
    {
        var state = new State(id, activity, "Study", at.AddMinutes(-minutes));
        var count = completed ? activity.Items.Length : Math.Min(1, activity.Items.Length - 1);
        for (var i = 0; i < count; i++)
        {
            var item = activity.Items[i];
            var correct = item.Type == "confirm" ? "confirmed" : item.Correct ?? item.Accepted?.FirstOrDefault() ?? "";
            var answer = item.Type != "confirm" && i < wrongAnswers
                ? item.Options?.FirstOrDefault(option => option != correct) ?? "I am still learning."
                : correct;
            var answeredAt = state.StartedAt + (at - state.StartedAt) * ((i + 1d) / (count + 1));
            state.Answers[item.Id] = Evaluate(item, answer, false, false, answeredAt);
        }
        if (completed)
        {
            state.Status = "Completed";
            state.CompletedAt = at;
            await GrantCompletionXpAsync(learner, state, at, ct);
        }
        db.Set<AcademicSession>().Add(new()
        {
            Id = id,
            LearnerId = learner,
            UpdatedAt = at,
            Payload = Encode(state)
        });
        await db.SaveChangesAsync(ct);
    }

    internal async Task SeedStudyBankAsync(Guid learner, DateTimeOffset now, int index, CancellationToken ct)
    {
        var (row, profile) = await LoadAsync(learner, ct);
        if (!profile.BankMigrated && profile.Bank.Count == 0)
        {
            var words = catalog.Words.Values.Where(word => word.Level == profile.Preferences.Level)
                .OrderBy(word => word.En, StringComparer.Ordinal).Skip(index % 3).Take(4 + index % 4).ToArray();
            foreach (var word in words)
                profile.Bank.Add(word.Id, new(0, now.AddDays(-1 - index % 10)));
        }
        if (profile.CheckIns.Length == 0)
            profile.CheckIns = [Day(now.AddDays(-1 - index % 3)), Day(now.AddDays(-8 - index % 5))];
        Save(learner, row, profile);
    }

    internal async Task SeedCurriculumVocabularyAsync(Guid learner, Guid group, Guid session, DateTimeOffset at, CancellationToken ct)
    {
        var input = new StartInput(CurriculumVocabularyPrefix + group.ToString("D"), "meaning", "Study", false, null, null);
        var activity = await CurriculumVocabularyActivityAsync(learner, input, ct);
        await SeedPracticeAsync(learner, session, activity, at, 4, 0, true, ct);
    }
}
