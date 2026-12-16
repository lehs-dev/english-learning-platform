using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record CompletionResultDto(
    Guid SessionId,
    Guid EnrollmentId,
    Guid CourseVersionId,
    Guid LessonId,
    string LessonTitle,
    string Mode,
    string Status,
    DateTimeOffset CompletedAt,
    decimal EffectivePassThreshold,
    decimal EarnedPoints,
    decimal MaxPoints,
    decimal? ScorePercent,
    bool? Passed,
    IReadOnlyList<CompletionExerciseResultDto> FinalAttempts,
    bool Perfect,
    IReadOnlyList<CompletionXpDto>? XpAwards = null,
    bool IsCourseLesson = false,
    IReadOnlyList<AnswerResultDto>? QuizAttempts = null
)
{
    public static CompletionResultDto FromSession(
        Session session,
        bool includeFeedback = true
    )
    {
        var result = session.Completion
            ?? throw new UseCaseException(
                404,
                "learning.result_not_found",
                "A completed result is not available."
            );
        var attempts = new List<CompletionExerciseResultDto>();
        foreach (var activity in session.Activities)
        {
            if (
                activity.ExerciseId is not Guid id
                || session.LatestValidAttempt(id) is not { } attempt
            )
                continue;
            if (attempt.EvaluatorVersion == QuizExercise.Version)
            {
                var review = includeFeedback
                    ? ExerciseEvaluator.ReviewQuiz(
                        activity.Payload,
                        activity.AnswerJson!,
                        attempt.ResponseJson
                    )
                    : null;
                attempts.Add(
                    new(
                        id,
                        attempt.IsCorrect,
                        session.EffectiveEarnedPoints(attempt),
                        attempt.MaxPoints,
                        null,
                        QuizAnswerFeedback: review
                    )
                );
                continue;
            }
            var references =
                includeFeedback
                && activity.EvaluatorVersion is { } evaluator
                && activity.AnswerJson is { } rubric
                    ? ExerciseEvaluator.RevealAnswer(
                        evaluator,
                        activity.Payload,
                        rubric
                    )
                    : null;
            var submitted = includeFeedback
                ? ReadSubmission(attempt, activity)
                : null;
            var comparison =
                ExerciseSchema.TypeForVersion(attempt.EvaluatorVersion)
                    == ExerciseType.Typing
                && submitted is { Count: 1 }
                && references is { Count: 1 }
                    ? new TypingComparisonDto(
                        ExerciseEvaluator.NormalizeTypingComparison(
                            attempt.EvaluatorVersion,
                            submitted[0]
                        ),
                        ExerciseEvaluator.NormalizeTypingComparison(
                            attempt.EvaluatorVersion,
                            references[0]
                        )
                    )
                    : null;
            attempts.Add(
                new(
                    id,
                    attempt.IsCorrect,
                    session.EffectiveEarnedPoints(attempt),
                    attempt.MaxPoints,
                    includeFeedback ? attempt.Feedback : null,
                    submitted,
                    references,
                    TypingComparison: comparison
                )
            );
        }
        return new(
            session.Id,
            session.EnrollmentId,
            session.CourseVersionId,
            session.LessonId,
            session.LessonTitle,
            session.Mode.ToString(),
            session.Status.ToString(),
            session.CompletedAt!.Value,
            session.EffectivePassThreshold,
            result.EarnedPoints,
            result.MaxPoints,
            result.ScorePercent,
            result.Passed,
            attempts,
            session.IsPerfect,
            IsCourseLesson: session.IsCourseLesson,
            QuizAttempts: session.IsCourseLesson && includeFeedback
                ? AnswerResultDto.QuizHistory(session)
                : null
        );
    }

    private static IReadOnlyList<string> ReadSubmission(
        AnswerSubmission attempt,
        SessionActivity activity
    )
    {
        using var response = JsonDocument.Parse(attempt.ResponseJson);
        if (response.RootElement.TryGetProperty("text", out var text))
            return [text.GetString()!];
        if (response.RootElement.TryGetProperty("answers", out var blanks))
            return blanks
                .EnumerateArray()
                .Select(answer => answer.GetString()!)
                .ToArray();

        var selected = response
            .RootElement.GetProperty("selectedOptionIds")
            .EnumerateArray()
            .Select(answer => answer.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        using var prompt = JsonDocument.Parse(activity.Payload);
        return prompt
            .RootElement.GetProperty("options")
            .EnumerateArray()
            .Where(option =>
                selected.Contains(option.GetProperty("id").GetString()!)
            )
            .Select(option => option.GetProperty("text").GetString()!)
            .ToArray();
    }
}
