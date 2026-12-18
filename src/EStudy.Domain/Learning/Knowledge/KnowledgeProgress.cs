namespace EStudy.Domain.Learning.Knowledge;

public sealed record KnowledgeProgress(
    string Stage,
    int Correct,
    int Misses,
    int DistinctDays,
    DateOnly NextReview,
    DateOnly LastSeen,
    string LastOutcome
)
{
    public static KnowledgeProgress From(IReadOnlyList<KnowledgeFact> facts)
    {
        var latest = facts.Last();
        var scored = facts
            .Where(x => x.Outcome is "Correct" or "Miss")
            .ToArray();
        var recent = scored
            .Reverse()
            .TakeWhile(x => x.Outcome == "Correct")
            .ToArray();
        var days = recent.Select(x => x.StudyDate).Distinct().Count();
        var contexts = recent.Select(x => x.LessonId).Distinct().Count();
        var mastered = recent.Length >= 3 && days >= 2 && contexts >= 2;
        var stage =
            mastered ? (days >= 3 ? "Maintain" : "Mastered")
            : recent.Length > 0 ? "Consolidate"
            : facts.All(x => x.Outcome == "Seen") ? "Seen"
            : "Learning";
        var anchor = scored.LastOrDefault()?.StudyDate ?? latest.StudyDate;
        var due = anchor.AddDays(
            stage switch
            {
                "Maintain" => 14,
                "Mastered" => 7,
                "Consolidate" when days >= 2 => 3,
                _ => 1,
            }
        );
        return new(
            stage,
            scored.Count(x => x.Outcome == "Correct"),
            scored.Count(x => x.Outcome == "Miss"),
            days,
            due,
            latest.StudyDate,
            latest.Outcome
        );
    }
}
