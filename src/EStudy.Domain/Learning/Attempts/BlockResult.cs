using EStudy.Domain.Common;

namespace EStudy.Domain.Learning.Attempts;

public sealed class BlockResult
{
    private BlockResult() { }

    internal BlockResult(long attemptId, AttemptBlock block)
    {
        AttemptId = attemptId;
        BlockId = block.BlockId;
        VersionId = block.VersionId;
    }

    public long AttemptId { get; private set; }
    public long BlockId { get; private set; }
    public long VersionId { get; private set; }
    public short? ChoiceNo { get; private set; }
    public string? AnswerText { get; private set; }
    public bool? IsCorrect { get; private set; }
    public int? PositionMs { get; private set; }
    public string? DraftText { get; private set; }
    public bool HintUsed { get; private set; }
    public bool Revealed { get; private set; }
    public short TryCount { get; private set; }
    public DateTime? DoneAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    internal void Record(
        AttemptBlock block,
        string kind,
        bool manual,
        string intent,
        string mode,
        short? choiceNo,
        string? text,
        int? positionMs,
        int activeSeconds,
        DateTime utc
    )
    {
        if (
            (mode == "Read" && kind != "Progress")
            || text?.Length > 2000
            || (choiceNo.HasValue && kind != "Answer")
            || (text is not null && kind is not ("Answer" or "Draft"))
            || (positionMs.HasValue && kind != "Progress")
        )
            throw Invalid();
        if (intent == "Test")
        {
            if (kind is "Hint" or "Reveal")
                throw new DomainException(
                    "learning.assistance_forbidden",
                    "Assistance is unavailable during a test."
                );
            if (DoneAt.HasValue && block.IsScored)
                throw new DomainException(
                    "learning.test_attempt_finalized",
                    "This test answer is final."
                );
        }
        switch (kind)
        {
            case "Draft"
                when block.IsTextAnswer && text is not null && !DoneAt.HasValue:
                DraftText = text;
                break;
            case "Hint"
                when !string.IsNullOrWhiteSpace(block.StudyHint)
                    && !DoneAt.HasValue:
                HintUsed = true;
                break;
            case "Reveal" when block.IsScored && !DoneAt.HasValue:
                block.Solution(mode);
                Revealed = true;
                break;
            case "Answer" when block.IsScored && TryCount < short.MaxValue:
                IsCorrect = block.Grade(mode, choiceNo, text);
                ChoiceNo = choiceNo;
                AnswerText = text;
                DraftText = null;
                TryCount++;
                DoneAt = utc;
                break;
            case "Progress" when block.Kind is "Video" or "Audio":
                var start = block.StartMs ?? 0;
                if (
                    positionMs is not int position
                    || position < start
                    || (!manual && block.EndMs == null)
                    || block.EndMs <= start
                    || position > block.EndMs
                )
                    throw Invalid();
                PositionMs = position;
                if (
                    block.EndMs is int end
                    && position == end
                    && (manual || (long)activeSeconds * 1000 >= end - start)
                )
                    DoneAt ??= utc;
                break;
            case "Progress"
                when (
                    block.Kind is "Text" or "Document" or "Card" or "Sound"
                    || mode == "Read" && block.Kind == "Translation"
                ) && positionMs is null:
                DoneAt ??= utc;
                break;
            default:
                throw Invalid();
        }
        UpdatedAt = utc;
    }

    private static DomainException Invalid() =>
        new(
            "learning.invalid_progress",
            "Invalid action or value for this block."
        );
}
