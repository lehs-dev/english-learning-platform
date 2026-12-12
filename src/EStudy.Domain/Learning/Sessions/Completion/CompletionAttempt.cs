namespace EStudy.Domain.Learning;

public sealed record CompletionAttempt(
    Guid ExerciseId,
    int AttemptNumber,
    bool IsAcceptedFinal,
    decimal? EarnedPoints
);
