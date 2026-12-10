using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

// Explicit post-submit projection. Never serialize AnswerSubmission itself.
// Conservative draft mode policy: Test acknowledges without grading disclosure.
public sealed record AnswerResultDto(Guid SubmissionId, Guid ExerciseId, int AttemptNumber, Guid Revision,
    DateTimeOffset OccurredAt, string EvaluatorVersion, bool? Correct, int? EarnedPoints, int MaxPoints, string? Feedback)
{
    public static AnswerResultDto From(AnswerSubmission attempt, SessionMode mode, int? effectiveEarnedPoints = null) => new(
        attempt.Id, attempt.ExerciseId, attempt.AttemptNumber, attempt.ResultRevision, attempt.OccurredAt,
        attempt.EvaluatorVersion, mode == SessionMode.Test ? null : attempt.IsCorrect,
        mode == SessionMode.Test ? null : effectiveEarnedPoints ?? attempt.EarnedPoints, attempt.MaxPoints,
        mode == SessionMode.Test ? null : attempt.Feedback);
}
