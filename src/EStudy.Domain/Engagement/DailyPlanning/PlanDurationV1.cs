namespace EStudy.Domain.Engagement;

public static class PlanDurationV1
{
    public const string Version = "duration/1";

    public static int? Activity(string schema, int? authoredSeconds = null)
    {
        int? fallback = schema switch
        {
            "instruction/1" => 60,
            "mcq/1" => 30,
            "fill-blank/1" => 45,
            "typing/1" or "typing/2" => 60,
            "quiz/1" => 180,
            _ => null,
        };
        return fallback is null ? null
            : authoredSeconds is > 0 ? authoredSeconds
            : fallback;
    }

    public static int? Lesson(IEnumerable<int?> activities)
    {
        long total = 0;
        foreach (var seconds in activities)
        {
            if (seconds is not > 0)
                return null;
            total += seconds.Value;
            if (total > int.MaxValue)
                return null;
        }
        return total > 0 ? (int)total : null;
    }

    public const int DueReviewSeconds = 30;
    public const int NewVocabularySeconds = 60;
}
