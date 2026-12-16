namespace EStudy.Domain.Learning;

// Inputs are projections of one server-owned session snapshot and its submissions.
public sealed record CompletionExercise(
    Guid ExerciseId,
    bool Required,
    decimal MaxPoints,
    bool IncludeWhenAttempted = false
);
