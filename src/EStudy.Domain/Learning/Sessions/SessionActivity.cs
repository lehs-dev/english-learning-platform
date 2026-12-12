using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.Learning;

// Frozen authored block with an optional learner acknowledgment.
// The server projects AnswerJson, Feedback and Hint according to mode and activity state.
// Activity identity is (SessionId, BlockId); position is one-based.
public sealed class SessionActivity
{
    private SessionActivity() { }

    public Guid SessionId { get; private set; }
    public Guid BlockId { get; private set; }
    public Guid? ExerciseId { get; private set; }
    public int Position { get; private set; }
    public BlockType Type { get; private set; }
    public string Payload { get; private set; } = null!;
    public string SchemaVersion { get; private set; } = null!;
    public string? EvaluatorVersion { get; private set; }
    public string? AnswerJson { get; private set; }
    public string? Feedback { get; private set; }
    public string? Hint { get; private set; }
    public bool Required { get; private set; }
    public bool RequiresAcknowledgment { get; private set; }
    public int MaxPoints { get; private set; }
    public DateTimeOffset? AcknowledgedAt { get; private set; }
    public string? AcknowledgmentKey { get; private set; }
    public Guid? AcknowledgmentExpectedRevision { get; private set; }

    internal void Acknowledge(
        DateTimeOffset now,
        string requestKey,
        Guid expectedRevision
    )
    {
        AcknowledgedAt = now;
        AcknowledgmentKey = requestKey;
        AcknowledgmentExpectedRevision = expectedRevision;
    }

    internal static SessionActivity Capture(Guid sessionId, ContentBlock block)
    {
        var exercise = block.Exercise;
        if (
            block.Id == Guid.Empty
            || block.Position < 1
            || string.IsNullOrWhiteSpace(block.Payload)
            || string.IsNullOrWhiteSpace(block.SchemaVersion)
            || (
                block.Type == BlockType.Exercise
                && (
                    exercise is null
                    || exercise.BlockId != block.Id
                    || exercise.Id == Guid.Empty
                    || exercise.MaxPoints is < 1 or > 100
                    || string.IsNullOrWhiteSpace(exercise.EvaluatorVersion)
                    || string.IsNullOrWhiteSpace(exercise.AnswerJson)
                )
            )
            || (block.Type == BlockType.Instruction && exercise is not null)
            || !Enum.IsDefined(block.Type)
        )
            throw new DomainException(
                "learning.invalid_snapshot",
                "Lesson has an invalid activity."
            );
        return new SessionActivity
        {
            SessionId = sessionId,
            BlockId = block.Id,
            ExerciseId = exercise?.Id,
            Position = block.Position,
            Type = block.Type,
            Payload = block.Payload,
            SchemaVersion = block.SchemaVersion,
            EvaluatorVersion = exercise?.EvaluatorVersion,
            AnswerJson = exercise?.AnswerJson,
            Feedback = exercise?.Feedback,
            Hint = exercise?.Hint,
            Required = exercise?.Required ?? false,
            RequiresAcknowledgment = block.RequiresAcknowledgment,
            MaxPoints = exercise?.MaxPoints ?? 0,
        };
    }
}
