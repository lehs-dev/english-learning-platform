using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using EStudy.Infrastructure.AcademicDemo.Contracts;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicCatalog
{
    internal static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );
    private readonly CatalogFixture fixture;
    private readonly Dictionary<
        (string Id, string Mode),
        CatalogActivity
    > activities;
    internal readonly Dictionary<string, Word> Words;
    internal readonly Dictionary<string, Word> WordsByTerm;

    public AcademicCatalog()
    {
        using var stream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream(
                "EStudy.Infrastructure.AcademicDemo.catalog.json"
            )!;
        fixture = JsonSerializer.Deserialize<CatalogFixture>(stream, Json)!;
        activities = fixture.Activities.ToDictionary(a => (a.Id, a.Mode));
        Words = fixture.Words.ToDictionary(w => w.Id);
        WordsByTerm = fixture.Words.ToDictionary(
            w => w.En,
            StringComparer.OrdinalIgnoreCase
        );
    }

    internal CatalogActivity? Find(string id, string mode) =>
        activities.GetValueOrDefault((id, mode));

    internal IEnumerable<CatalogActivity> Activities => fixture.Activities;

    internal IEnumerable<CatalogActivity> LessonActivities(string id) =>
        fixture.Activities.Where(activity => activity.Id == id);

    internal static object[] ModuleProgress(
        IReadOnlyList<CatalogActivity> available,
        IReadOnlySet<string> done,
        int vocabularyCompleted
    ) =>
        available
            .Where(activity => activity.Module != "Vocabulary")
            .GroupBy(activity => activity.Module)
            .Select(group =>
                (
                    Module: group.Key,
                    Keys: group
                        .Select(a => a.CompletionKey)
                        .Distinct()
                        .ToArray()
                )
            )
            .Select(group =>
                (object)
                    new
                    {
                        module = group.Module,
                        completed = group.Keys.Count(done.Contains),
                        total = (int?)group.Keys.Length,
                    }
            )
            .Append(
                new
                {
                    module = "Vocabulary",
                    completed = vocabularyCompleted,
                    total = (int?)null,
                }
            )
            .ToArray();

    public IReadOnlyList<PlanItem> Plan =>
        fixture
            .Plan.Select(row => new PlanItem(
                row[0].GetString()!,
                row[1].GetString()!,
                row[2].GetString()!,
                row[3].GetInt32()
            ))
            .ToArray();

    internal static IReadOnlyList<PlanItem> DailyPlan(
        IReadOnlyList<CatalogActivity> available,
        IReadOnlyList<Word> words,
        string level,
        int minutes,
        IReadOnlySet<string> done,
        IReadOnlySet<string> todayDone,
        IReadOnlyDictionary<string, decimal> active,
        IReadOnlyList<PlanItem> courseTasks
    )
    {
        var levels = new[] { "A1", "A2", "B1", "B2", "C1", "C2" };
        var levelIndex = Array.IndexOf(levels, level);
        var preferred = courseTasks.Concat(Candidates(level)).ToArray();
        var other = levels
            .Where(candidate => candidate != level)
            .SelectMany(Candidates)
            .ToArray();
        var plan = preferred
            .Concat(other)
            .DistinctBy(item => item.CompletionKey)
            .Where(item =>
                todayDone.Contains(item.CompletionKey)
                || active.ContainsKey(item.CompletionKey)
            )
            .Select(item => new
            {
                Item = item,
                Remaining = todayDone.Contains(item.CompletionKey)
                    ? 0
                    : Math.Max(
                        1,
                        (int)
                            Math.Ceiling(
                                item.Minutes * active[item.CompletionKey]
                            )
                    ),
            })
            .ToList();
        var included = plan.Select(row => row.Item.CompletionKey)
            .ToHashSet(StringComparer.Ordinal);
        var remaining = Math.Max(
            0,
            minutes - plan.Sum(row => row.Item.Minutes)
        );
        var queue = preferred
            .Where(item =>
                !done.Contains(item.CompletionKey)
                && !included.Contains(item.CompletionKey)
            )
            .ToArray();
        if (!queue.Any(item => item.Minutes <= remaining))
            queue = levels
                .Take(Math.Max(0, levelIndex))
                .Reverse()
                .SelectMany(Candidates)
                .Where(item =>
                    !done.Contains(item.CompletionKey)
                    && !included.Contains(item.CompletionKey)
                )
                .ToArray();
        foreach (var item in queue)
        {
            if (item.Minutes > remaining || !included.Add(item.CompletionKey))
                continue;
            plan.Add(new { Item = item, Remaining = item.Minutes });
            remaining -= item.Minutes;
        }
        return plan.Select(row =>
                row.Item with
                {
                    RemainingMinutes = row.Remaining,
                }
            )
            .ToArray();

        IEnumerable<PlanItem> Candidates(string candidate) =>
            Suggestions(candidate, available, words);
    }

    private static IEnumerable<PlanItem> Suggestions(
        string level,
        IReadOnlyList<CatalogActivity> available,
        IReadOnlyList<Word> words
    )
    {
        foreach (
            var activity in available.Where(activity => activity.Level == level)
        )
        {
            var suggestion = (activity.Module, activity.Mode) switch
            {
                ("Typing", "copy") => new PlanItem(
                    "Gõ câu",
                    activity.Title,
                    activity.Id,
                    5
                ),
                ("Grammar", "choice") => new PlanItem(
                    "Ngữ pháp",
                    activity.Title,
                    activity.Id,
                    4
                ),
                ("Reading", "comprehension") => new PlanItem(
                    "Đọc hiểu",
                    activity.Title,
                    activity.Id,
                    6,
                    activity.CompletionKey
                ),
                ("Video", "dictation") => new PlanItem(
                    "Video",
                    activity.Title,
                    activity.Id,
                    5,
                    activity.CompletionKey
                ),
                _ => null,
            };
            if (suggestion is not null)
                yield return suggestion;
        }
        if (words.Any(word => word.Level == level))
            yield return new(
                "Từ vựng",
                $"Từ vựng {level}",
                $"tu-vung/mo-rong-{level.ToLowerInvariant()}",
                5
            );
    }

    internal static IReadOnlyList<Word> Dictionary(
        IReadOnlyList<Word> words,
        string? query,
        string? language
    )
    {
        if (
            language is not (null or "en" or "vi")
            || query is { Length: > 160 }
        )
            throw AcademicStudy.Invalid(
                "Chọn ngôn ngữ tra cứu hợp lệ và nhập không quá 160 ký tự."
            );
        var key = SearchKey(query ?? "");
        if (key.Length == 0)
            return words;
        return words
            .Select(word =>
                (Word: word, Rank: DictionaryRank(word, key, language))
            )
            .Where(row => row.Rank < int.MaxValue)
            .OrderBy(row => row.Rank)
            .ThenBy(row => row.Word.En, StringComparer.Ordinal)
            .Select(row => row.Word)
            .ToArray();
    }

    private static int DictionaryRank(Word word, string key, string? language)
    {
        if (language != "vi")
        {
            var term = SearchKey(word.En);
            if (term == key)
                return 0;
            if (word.Forms?.Any(form => SearchKey(form) == key) == true)
                return 1;
            if (term.StartsWith(key, StringComparison.Ordinal))
                return 2;
            if (
                term.Contains(key, StringComparison.Ordinal)
                || SearchKey(word.Collocation ?? "")
                    .Contains(key, StringComparison.Ordinal)
            )
                return 4;
        }
        if (language == "en")
            return int.MaxValue;
        var meaning = SearchKey(word.Vi);
        if (
            meaning == key
            || word.Senses?.Any(sense => SearchKey(sense.Vi) == key) == true
        )
            return 3;
        return
            meaning.Contains(key, StringComparison.Ordinal)
            || word.Senses?.Any(sense =>
                SearchKey(sense.Vi).Contains(key, StringComparison.Ordinal)
            ) == true
            ? 4
            : int.MaxValue;
    }

    internal static string SearchKey(string text) =>
        Regex
            .Replace(
                text.Normalize(System.Text.NormalizationForm.FormD),
                @"\p{Mn}",
                ""
            )
            .Trim()
            .ToLowerInvariant()
            .Replace('đ', 'd')
            .Replace('’', '\'');

    internal static string StudyKey(string id) =>
        id.StartsWith("tu-vung/", StringComparison.Ordinal)
            ? string.Join('/', id.Split('/').Take(2))
            : id;
}
