using System.Text.RegularExpressions;
using EStudy.Application.SelfStudy.Catalog;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;

namespace EStudy.Application.SelfStudy.Vocabulary;

public static class VocabularyCatalogPolicy
{
    public static VocabularyWord[] Nearby(
        IReadOnlyList<VocabularyWord> words,
        string? query
    )
    {
        var key = SearchKey(query ?? "");
        if (key.Length is < 3 or > 32)
            return [];
        var max = Math.Min(2, key.Length / 3);
        var row = new int[key.Length + 1];
        int Distance(string term)
        {
            for (var column = 0; column < row.Length; column++)
                row[column] = column;
            for (var index = 0; index < term.Length; index++)
            {
                var diagonal = row[0];
                row[0] = index + 1;
                for (var column = 1; column < row.Length; column++)
                {
                    var old = row[column];
                    row[column] = Math.Min(
                        Math.Min(row[column - 1] + 1, old + 1),
                        diagonal + (term[index] == key[column - 1] ? 0 : 1)
                    );
                    diagonal = old;
                }
            }
            return row[^1];
        }
        return words
            .Select(word => (Word: word, Term: SearchKey(word.En)))
            .Where(item => Math.Abs(item.Term.Length - key.Length) <= max)
            .Select(item => (item.Word, Distance: Distance(item.Term)))
            .Where(item => item.Distance <= max)
            .OrderBy(item => item.Distance)
            .ThenBy(item => item.Word.En, StringComparer.Ordinal)
            .Take(5)
            .Select(item => item.Word)
            .ToArray();
    }

    public static bool HasLevel(VocabularyWord word, string level) =>
        (word.Levels ?? []).Contains(level, StringComparer.Ordinal)
        || word.Level == level;

    public static IEnumerable<VocabularyWord> InBank(
        IEnumerable<VocabularyWord> words,
        string? bank
    ) =>
        bank switch
        {
            null or "" => words,
            "cot-loi" or "oxford-3000" => words.Where(word =>
                HasLevel(word, "A1")
                || HasLevel(word, "A2")
                || HasLevel(word, "B1")
            ),
            "nang-cao" => words.Where(word =>
                HasLevel(word, "B2") || HasLevel(word, "C1")
            ),
            "oxford-5000" => words.Where(word =>
                HasLevel(word, "B2")
                || HasLevel(word, "C1")
                || HasLevel(word, "C2")
            ),
            _ when Regex.IsMatch(
                    bank,
                    @"^(ielts|toeic|mo-rong)-(a1|a2|b1|b2|c1|c2)$"
                ) => words.Where(word =>
                HasLevel(
                    word,
                    bank[(bank.LastIndexOf('-') + 1)..].ToUpperInvariant()
                )
            ),
            _ when bank.StartsWith("chu-de-", StringComparison.Ordinal) =>
                words.Where(word =>
                    "chu-de-" + SearchKey(word.Topic ?? "").Replace(' ', '-')
                    == bank
                ),
            _ => [],
        };
}
