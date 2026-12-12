using System.Text.RegularExpressions;
using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy.Catalog;

public static class StudyCatalogPolicy
{
    public static object[] ModuleProgress(
        IReadOnlyList<StudyActivityDefinition> available,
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

    public static IReadOnlyList<StudyPlanItem> DailyPlan(
        IReadOnlyList<StudyActivityDefinition> available,
        IReadOnlyList<VocabularyWord> words,
        string level,
        int minutes,
        IReadOnlySet<string> done,
        IReadOnlySet<string> todayDone,
        IReadOnlyDictionary<string, decimal> active,
        IReadOnlyList<StudyPlanItem> courseTasks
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

        IEnumerable<StudyPlanItem> Candidates(string candidate) =>
            Suggestions(candidate, available, words);
    }

    private static IEnumerable<StudyPlanItem> Suggestions(
        string level,
        IReadOnlyList<StudyActivityDefinition> available,
        IReadOnlyList<VocabularyWord> words
    )
    {
        foreach (
            var activity in available.Where(activity => activity.Level == level)
        )
        {
            var suggestion = (activity.Module, activity.Mode) switch
            {
                ("Typing", "copy") => new StudyPlanItem(
                    "Gõ câu",
                    activity.Title,
                    activity.Id,
                    5
                ),
                ("Grammar", "choice") => new StudyPlanItem(
                    "Ngữ pháp",
                    activity.Title,
                    activity.Id,
                    4
                ),
                ("Reading", "comprehension") => new StudyPlanItem(
                    "Đọc hiểu",
                    activity.Title,
                    activity.Id,
                    6,
                    activity.CompletionKey
                ),
                ("Video", "dictation") => new StudyPlanItem(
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

    public static IReadOnlyList<VocabularyWord> Dictionary(
        IReadOnlyList<VocabularyWord> words,
        string? query,
        string? language
    )
    {
        if (
            language is not (null or "en" or "vi")
            || query is { Length: > 160 }
        )
            throw SelfStudyErrors.Invalid(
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

    private static int DictionaryRank(
        VocabularyWord word,
        string key,
        string? language
    )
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

    public static string SearchKey(string text) =>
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

    public static string StudyKey(string id) =>
        id.StartsWith("tu-vung/", StringComparison.Ordinal)
            ? string.Join('/', id.Split('/').Take(2))
            : id;
}
