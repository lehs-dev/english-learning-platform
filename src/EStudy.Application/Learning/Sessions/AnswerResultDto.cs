using System.Text.Json.Serialization;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

// Explicit post-submit projection. Never serialize AnswerSubmission itself.
// Conservative draft mode policy: Test acknowledges without grading disclosure.
public sealed record AnswerResultDto(
    Guid SubmissionId,
    Guid ExerciseId,
    int AttemptNumber,
    Guid Revision,
    DateTimeOffset OccurredAt,
    string EvaluatorVersion,
    bool? Correct,
    int? EarnedPoints,
    int MaxPoints,
    string? Feedback,
    [property: JsonPropertyName("quizReview")]
        IReadOnlyList<QuizAnswerFeedback>? QuizAnswerFeedback = null
)
{
    public static AnswerResultDto From(
        AnswerSubmission attempt,
        SessionMode mode,
        int? effectiveEarnedPoints = null
    ) =>
        new(
            attempt.Id,
            attempt.ExerciseId,
            attempt.AttemptNumber,
            attempt.ResultRevision,
            attempt.OccurredAt,
            attempt.EvaluatorVersion,
            mode == SessionMode.Test ? null : attempt.IsCorrect,
            mode == SessionMode.Test
                ? null
                : effectiveEarnedPoints ?? attempt.EarnedPoints,
            attempt.MaxPoints,
            mode == SessionMode.Test ? null : attempt.Feedback
        );

    public static AnswerResultDto FromSession(
        Session session,
        AnswerSubmission attempt,
        int? effectiveEarnedPoints = null
    )
    {
        var result = From(attempt, session.Mode, effectiveEarnedPoints);
        if (
            session.Mode == SessionMode.Test
            || attempt.EvaluatorVersion != QuizExercise.Version
        )
            return result;
        var activity = session.Activities.Single(activity =>
            activity.ExerciseId == attempt.ExerciseId
        );
        return result with
        {
            QuizAnswerFeedback = ExerciseEvaluator.ReviewQuiz(
                activity.Payload,
                activity.AnswerJson!,
                attempt.ResponseJson
            ),
        };
    }

    internal static AnswerResultDto[] QuizHistory(Session session)
    {
        var attempts = session
            .AnswerSubmissions.Where(attempt =>
                attempt.EvaluatorVersion == QuizExercise.Version
            )
            .OrderByDescending(attempt => attempt.OccurredAt)
            .ThenByDescending(attempt => attempt.AttemptNumber);
        return (session.IsCourseLesson ? attempts : attempts.Take(30))
            .Select(attempt => FromSession(session, attempt))
            .ToArray();
    }
}
