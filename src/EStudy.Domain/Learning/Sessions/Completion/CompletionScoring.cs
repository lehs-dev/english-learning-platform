using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.Learning;

// The snapshot determines which activities contribute to a final score.
public static class CompletionScoring
{
    internal static CompletionScore ForSession(
        IReadOnlyList<SessionActivity> activities,
        IEnumerable<CompletionAttempt> attempts,
        decimal threshold,
        bool courseLesson
    )
    {
        if (
            activities.Any(activity =>
                activity.RequiresAcknowledgment
                && activity.AcknowledgedAt is null
            )
        )
            throw new DomainException(
                "learning.required_activity_incomplete",
                "Acknowledge the required instructions before completing."
            );
        var exercises = activities
            .Where(activity => activity.ExerciseId.HasValue)
            .Select(activity =>
            {
                var optionalQuiz =
                    courseLesson
                    && activity.SchemaVersion == QuizExercise.Version;
                return new CompletionExercise(
                    activity.ExerciseId!.Value,
                    activity.Required && !optionalQuiz,
                    activity.MaxPoints,
                    optionalQuiz
                );
            });
        return Calculate(
            exercises,
            attempts,
            threshold,
            classifyPass: !courseLesson
        );
    }

    public static CompletionScore Calculate(
        IEnumerable<CompletionExercise> exercises,
        IEnumerable<CompletionAttempt> attempts,
        decimal effectivePassThreshold,
        bool classifyPass = true
    )
    {
        if (effectivePassThreshold is < 0m or > 100m)
            throw new DomainException(
                "learning.invalid_threshold",
                "Pass threshold must be 0-100."
            );

        var snapshot = new Dictionary<Guid, CompletionExercise>();
        foreach (var exercise in exercises)
        {
            if (
                exercise.ExerciseId == Guid.Empty
                || exercise.MaxPoints < 0m
                || !snapshot.TryAdd(exercise.ExerciseId, exercise)
            )
                throw InvalidSnapshot();
        }

        var latest = new Dictionary<Guid, CompletionAttempt>();
        var seen = new HashSet<(Guid ExerciseId, int AttemptNumber)>();
        foreach (var attempt in attempts)
        {
            if (
                !snapshot.TryGetValue(attempt.ExerciseId, out var exercise)
                || attempt.AttemptNumber <= 0
                || !seen.Add((attempt.ExerciseId, attempt.AttemptNumber))
            )
                throw InvalidSnapshot();

            if (!attempt.IsAcceptedFinal)
                continue;

            if (
                attempt.EarnedPoints is not decimal earned
                || earned < 0m
                || earned > exercise.MaxPoints
            )
                throw InvalidSnapshot();

            if (
                !latest.TryGetValue(attempt.ExerciseId, out var previous)
                || attempt.AttemptNumber > previous.AttemptNumber
            )
                latest[attempt.ExerciseId] = attempt;
        }

        decimal totalEarned = 0m;
        decimal totalMax = 0m;
        foreach (var exercise in snapshot.Values)
        {
            if (!exercise.Required && !exercise.IncludeWhenAttempted)
                continue;
            if (!latest.TryGetValue(exercise.ExerciseId, out var attempt))
            {
                if (exercise.Required)
                    throw new DomainException(
                        "learning.required_activity_incomplete",
                        "Required activity is incomplete."
                    );
                continue;
            }

            totalEarned += attempt.EarnedPoints!.Value;
            totalMax += exercise.MaxPoints;
        }

        if (totalMax == 0m)
            return new CompletionScore(totalEarned, totalMax, null, null);

        // Compare exact products rather than the rounded display percentage.
        bool? passed = classifyPass
            ? totalEarned * 100m >= totalMax * effectivePassThreshold
            : null;
        var percent = decimal.Round(
            totalEarned / totalMax * 100m,
            6,
            MidpointRounding.ToEven
        );
        return new CompletionScore(totalEarned, totalMax, percent, passed);
    }

    private static DomainException InvalidSnapshot() =>
        new(
            "learning.invalid_completion_snapshot",
            "Invalid exercise or attempt snapshot."
        );
}
