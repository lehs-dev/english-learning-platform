using EStudy.Domain.Common;

namespace EStudy.Domain.Learning.Attempts;

public sealed record AttemptMaterial(
    long LessonId,
    long VersionId,
    string Module,
    long? ClassId,
    string VersionState,
    string CompletionRule,
    string Title,
    IReadOnlyList<AttemptBlock> Blocks
)
{
    public long? RetryOfId { get; private init; }
    public string? RetryMode { get; private init; }
    public Guid? RetryOwner { get; private init; }

    public AttemptMaterial ForRetry(
        LearningAttempt original,
        IReadOnlyCollection<BlockResult> answers
    )
    {
        if (
            original.State != "Completed"
            || original.Module != Module
            || original.ClassId != ClassId
            || original.LessonId != LessonId
            || original.VersionId != VersionId
            || RetryOfId.HasValue
        )
            throw new DomainException(
                "learning.invalid_retry",
                "Retry a completed attempt on the same version."
            );
        var missed = answers
            .Where(result =>
                result.AttemptId == original.Id
                && result.VersionId == VersionId
                && result.IsCorrect == false
                && result.DoneAt.HasValue
            )
            .Select(result => result.BlockId)
            .ToHashSet();
        var subset = Blocks
            .Where(block => missed.Contains(block.BlockId))
            .Select(block => block with { Required = true })
            .ToArray();
        if (subset.Length == 0 || subset.Length != missed.Count)
            throw new DomainException(
                "learning.no_missed_answers",
                "No missed answers are available."
            );
        return this with
        {
            RetryMode = original.Mode,
            Blocks = subset,
            RetryOfId = original.Id,
            RetryOwner = original.LearnerId,
        };
    }

    public AttemptBlock Block(long blockId) =>
        Blocks.SingleOrDefault(block =>
            block.BlockId == blockId && block.VersionId == VersionId
        )
        ?? throw new DomainException(
            "learning.block_not_in_version",
            "Block not found in this attempt."
        );
}
