namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record StudyScore(
    int Answered,
    int TotalItems,
    int? Earned,
    int? Total,
    int? Percent,
    int Assisted,
    string[] MissedIds
)
{
    internal static StudyScore Calculate(
        StudyItem[] items,
        IReadOnlyDictionary<string, StudyAnswer> answers
    )
    {
        var scored = items
            .Where(item => item.Type is "text" or "choice")
            .ToArray();
        var earned = scored.Sum(item =>
            answers.GetValueOrDefault(item.Id)?.Earned ?? 0
        );
        return new(
            answers.Count,
            items.Length,
            scored.Length == 0 ? null : earned,
            scored.Length == 0 ? null : scored.Length,
            scored.Length == 0
                ? null
                : (int)
                    Math.Round(
                        100.0 * earned / scored.Length,
                        MidpointRounding.AwayFromZero
                    ),
            answers.Values.Count(a => a.Assisted),
            scored
                .Where(item =>
                    answers.TryGetValue(item.Id, out var answer)
                    && answer.Earned != 1
                )
                .Select(item => item.Id)
                .ToArray()
        );
    }
}
