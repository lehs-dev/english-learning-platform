using EStudy.Domain.Common;

namespace EStudy.Domain.Learning.Attempts;

public sealed class AttemptAction
{
    private AttemptAction() { }

    public long Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public string RequestKey { get; private set; } = null!;
    public byte[] PayloadHash { get; private set; } = null!;
    public long AttemptId { get; private set; }
    public long VersionId { get; private set; }
    public long? BlockId { get; private set; }
    public string Kind { get; private set; } = null!;
    public string? AnswerJson { get; private set; }
    public string ResponseJson { get; private set; } = null!;
    public DateTime OccurredAt { get; private set; }

    public static AttemptAction Record(
        LearningAttempt attempt,
        string requestKey,
        byte[] payloadHash,
        string kind,
        long? blockId,
        string? answerJson,
        string responseJson,
        DateTime utc
    )
    {
        RequireKey(requestKey);
        if (
            payloadHash.Length != 32
            || string.IsNullOrWhiteSpace(responseJson)
            || (kind == "Answer" && string.IsNullOrWhiteSpace(answerJson))
        )
            throw new DomainException(
                "learning.invalid_request",
                "Invalid attempt action receipt."
            );
        return new()
        {
            LearnerId = attempt.LearnerId,
            AttemptId = attempt.Id,
            VersionId = attempt.VersionId,
            RequestKey = requestKey,
            PayloadHash = payloadHash.ToArray(),
            Kind = kind,
            BlockId = blockId,
            AnswerJson = answerJson,
            ResponseJson = responseJson,
            OccurredAt = utc,
        };
    }

    public static void RequireKey(string key)
    {
        if (
            string.IsNullOrWhiteSpace(key)
            || key.Length > 128
            || key.Trim() != key
        )
            throw new DomainException(
                "learning.invalid_request_key",
                "Provide a stable request key."
            );
    }
}
