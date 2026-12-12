namespace EStudy.Domain.Content;

// Pure, version-pinned grading for UC-07 and UC-22. The caller supplies
// server-owned prompt/rubric, never values from the answer request.
public sealed record ExerciseEvaluation(
    string EvaluatorVersion,
    bool IsCorrect,
    int EarnedPoints
);
