using EStudy.Domain.Content;

namespace EStudy.Domain.Learning;

// A deterministic final attempt. No mutators or public constructor: the
// Session root assigns its number, evaluation, timestamp and revision.
public sealed class AnswerSubmission
{
    private AnswerSubmission() { }

    public Guid Id { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid BlockId { get; private set; }
    public Guid ExerciseId { get; private set; }
    public string RequestKey { get; private set; } = null!;
    public string PayloadHash { get; private set; } = null!;
    public int AttemptNumber { get; private set; }
    public string ResponseJson { get; private set; } = null!;
    public string EvaluatorVersion { get; private set; } = null!;
    public bool IsCorrect { get; private set; }
    public bool HintUsed { get; private set; }
    public bool Revealed { get; private set; }
    public int EarnedPoints { get; private set; }
    public int MaxPoints { get; private set; }
    public string? Feedback { get; private set; }
    public Guid ResultRevision { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    internal static AnswerSubmission Create(
        Guid id,
        Guid sessionId,
        Guid blockId,
        Guid exerciseId,
        string key,
        string hash,
        int number,
        string responseJson,
        ExerciseEvaluation evaluation,
        int maxPoints,
        string? feedback,
        Guid revision,
        DateTimeOffset now,
        bool hintUsed,
        bool revealed
    ) =>
        new()
        {
            Id = id,
            SessionId = sessionId,
            BlockId = blockId,
            ExerciseId = exerciseId,
            RequestKey = key,
            PayloadHash = hash,
            AttemptNumber = number,
            ResponseJson = responseJson,
            EvaluatorVersion = evaluation.EvaluatorVersion,
            IsCorrect = evaluation.IsCorrect,
            HintUsed = hintUsed,
            Revealed = revealed,
            EarnedPoints = revealed ? 0 : evaluation.EarnedPoints,
            MaxPoints = maxPoints,
            Feedback = feedback,
            ResultRevision = revision,
            OccurredAt = now,
        };
}
