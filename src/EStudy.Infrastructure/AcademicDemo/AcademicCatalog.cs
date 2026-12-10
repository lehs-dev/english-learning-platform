using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicCatalog
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly Fixture fixture;
    private readonly Dictionary<(string Id, string Mode), Activity> activities;
    internal readonly Dictionary<string, Word> Words;
    internal readonly Dictionary<string, Word> WordsByTerm;

    public AcademicCatalog()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("EStudy.Infrastructure.AcademicDemo.catalog.json")!;
        fixture = JsonSerializer.Deserialize<Fixture>(stream, Json)!;
        activities = fixture.Activities.ToDictionary(a => (a.Id, a.Mode));
        Words = fixture.Words.ToDictionary(w => w.Id);
        WordsByTerm = fixture.Words.ToDictionary(w => w.En, StringComparer.OrdinalIgnoreCase);
    }

    internal Activity? Find(string id, string mode) => activities.GetValueOrDefault((id, mode));
    internal IEnumerable<Activity> Activities => fixture.Activities;

    internal object[] ModuleProgress(IReadOnlySet<string> done, int vocabularyCompleted) => fixture.Activities
        .Where(activity => activity.Module != "Vocabulary").GroupBy(activity => activity.Module)
        .Select(group => (Module: group.Key, Keys: group.Select(a => a.CompletionKey).Distinct().ToArray()))
        .Select(group => (object)new { module = group.Module, completed = group.Keys.Count(done.Contains), total = (int?)group.Keys.Length })
        .Append(new { module = "Vocabulary", completed = vocabularyCompleted, total = (int?)null }).ToArray();
    public IReadOnlyList<PlanItem> Plan => fixture.Plan.Select(row => new PlanItem(row[0].GetString()!,
        row[1].GetString()!, row[2].GetString()!, row[3].GetInt32())).ToArray();

    internal IReadOnlyList<PlanItem> AssignmentOptions => Plan.Concat(fixture.Activities.Where(a =>
        (a.Module, a.Mode) is ("Typing", "translate") or ("Grammar", "choice") or ("Reading", "comprehension") or ("Video", "dictation"))
        .Select(a => new PlanItem(a.Module, $"{a.Level} · {a.Title}", a.Id, 0, a.CompletionKey)))
        .DistinctBy(item => item.Id).ToArray();

    internal IReadOnlyList<PlanItem> DailyPlan(string level, int minutes, IReadOnlySet<string> done,
        IReadOnlySet<string> todayDone, IReadOnlyDictionary<string, decimal> active, IReadOnlyList<PlanItem> guidedTasks)
    {
        var levels = new[] { "A1", "A2", "B1", "B2", "C1", "C2" };
        var levelIndex = Array.IndexOf(levels, level);
        var preferred = guidedTasks.Concat(Candidates(level)).ToArray();
        var other = levels.Where(candidate => candidate != level).SelectMany(Candidates).ToArray();
        var plan = preferred.Concat(other).DistinctBy(item => item.CompletionKey)
            .Where(item => todayDone.Contains(item.CompletionKey) || active.ContainsKey(item.CompletionKey))
            .Select(item => new { Item = item, Remaining = todayDone.Contains(item.CompletionKey) ? 0 :
                Math.Max(1, (int)Math.Ceiling(item.Minutes * active[item.CompletionKey])) }).ToList();
        var included = plan.Select(row => row.Item.CompletionKey).ToHashSet(StringComparer.Ordinal);
        var remaining = Math.Max(0, minutes - plan.Sum(row => row.Item.Minutes));
        var queue = preferred.Where(item => !done.Contains(item.CompletionKey) && !included.Contains(item.CompletionKey)).ToArray();
        if (!queue.Any(item => item.Minutes <= remaining))
            queue = levels.Take(Math.Max(0, levelIndex)).Reverse().SelectMany(Candidates)
                .Where(item => !done.Contains(item.CompletionKey) && !included.Contains(item.CompletionKey)).ToArray();
        foreach (var item in queue)
        {
            if (item.Minutes > remaining || !included.Add(item.CompletionKey)) continue;
            plan.Add(new { Item = item, Remaining = item.Minutes });
            remaining -= item.Minutes;
        }
        return plan.Select(row => row.Item with { RemainingMinutes = row.Remaining }).ToArray();
    }

    private IEnumerable<PlanItem> Candidates(string level)
    {
        foreach (var activity in fixture.Activities.Where(activity => activity.Level == level))
        {
            var suggestion = (activity.Module, activity.Mode) switch
            {
                ("Typing", "copy") => new PlanItem("Gõ câu", activity.Title, activity.Id, 5),
                ("Grammar", "choice") => new PlanItem("Ngữ pháp", activity.Title, activity.Id, 4),
                ("Reading", "comprehension") => new PlanItem("Đọc hiểu", activity.Title, activity.Id, 6, activity.CompletionKey),
                ("Video", "dictation") => new PlanItem("Video", activity.Title, activity.Id, 5, activity.CompletionKey),
                _ => null,
            };
            if (suggestion is not null) yield return suggestion;
        }
        if (fixture.Words.Any(word => word.Level == level))
            yield return new("Từ vựng", $"Từ vựng {level}", $"tu-vung/mo-rong-{level.ToLowerInvariant()}", 5);
    }

    public IReadOnlyList<Word> Dictionary(string? query)
    {
        var key = SearchKey(query ?? "");
        if (key.Length == 0) return fixture.Words;
        return fixture.Words.Select(word => new
        {
            Word = word, Rank = SearchKey(word.En) == key ? 0 : word.Forms?.Any(x => SearchKey(x) == key) == true ? 1
                : SearchKey(word.En).StartsWith(key, StringComparison.Ordinal) ? 2
                : SearchKey(word.En).Contains(key, StringComparison.Ordinal) ||
                  SearchKey(word.Vi).Contains(key, StringComparison.Ordinal) ||
                  word.Senses?.Any(x => SearchKey(x.Vi).Contains(key, StringComparison.Ordinal)) == true ||
                  SearchKey(word.Collocation ?? "").Contains(key, StringComparison.Ordinal) ? 3 : 4
        }).Where(x => x.Rank < 4).OrderBy(x => x.Rank).ThenBy(x => x.Word.En)
            .Select(x => x.Word).ToArray();
    }

    internal static string SearchKey(string text) =>
        Regex.Replace(text.Normalize(System.Text.NormalizationForm.FormD), @"\p{Mn}", "")
            .Trim().ToLowerInvariant().Replace('đ', 'd');

    private sealed record Fixture(Activity[] Activities, Word[] Words, JsonElement[][] Plan);
    public sealed record PlanItem(string Type, string Title, string Id, int Minutes, string? ActivityCompletionKey = null,
        int? RemainingMinutes = null)
    {
        public string CompletionKey => ActivityCompletionKey ?? StudyKey(Id);
    }

    internal static string StudyKey(string id) => id.StartsWith("tu-vung/", StringComparison.Ordinal)
        ? string.Join('/', id.Split('/').Take(2))
        : id;
    public sealed record Word(string Id, string En, string Vi, string? Ipa, string? IpaUS, string? Type,
        string? Example, string? Trans, string? Topic, string? Level, string? Collocation, string[]? Forms,
        string[]? Synonyms, Sense[]? Senses, bool Oxford3, bool Oxford5);
    public sealed record Sense(string? Id, string Vi, string? Type, string? Example, string? Trans);
    internal sealed record Activity(string Id, string CompletionKey, string Module, string Title, string? Level,
        string Mode, int Version, Item[] Items);
    internal sealed record Item(string Id, string Type, string Prompt, string[]? Options, string? Correct,
        string[]? Accepted, string? Audio, string? Reference, string? Translation, string? Explanation,
        int? Cue, bool Record, string? Word, string? Back, string? Ipa, bool Visible);
}
