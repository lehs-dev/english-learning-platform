using EStudy.Domain.Content;

namespace EStudy.Domain.Engagement;

public static class PlanDurationV1
{
    public const string Version = "duration/1";

    public static int? Activity(string schema, int? authoredSeconds = null)
    {
        int? fallback =
            schema == "instruction/1"
                ? 60
                : ExerciseSchema.TypeForVersion(schema) switch
                {
                    ExerciseType.Mcq => 30,
                    ExerciseType.FillBlank => 45,
                    ExerciseType.Typing => 60,
                    ExerciseType.Quiz => 180,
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
