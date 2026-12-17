using EStudy.Domain.Learning.Attempts;

namespace EStudy.Application.Learning.Attempts;

public sealed record AttemptBlockView(
    long BlockId,
    int SortNo,
    string Kind,
    bool Required,
    string? TextEn,
    string? TextVi,
    long? AssetId,
    long? SenseId,
    long? SoundId,
    int? StartMs,
    int? EndMs,
    IReadOnlyList<AttemptChoiceView> Choices,
    string? DraftText,
    string? AnswerText,
    short? ChoiceNo,
    int? PositionMs,
    short TryCount,
    bool Done,
    bool? IsCorrect,
    string? Hint,
    string? Solution,
    string? Explanation
)
{
    internal static AttemptBlockView Project(
        LearningAttempt attempt,
        AttemptBlock block,
        BlockResult? result
    )
    {
        var completed = attempt.State == "Completed";
        var hide = attempt.Intent == "Test" && !completed;
        var answered = result?.DoneAt is not null;
        var solution =
            !hide
            && block.IsScored
            && (result?.Revealed == true || completed && answered);
        return new(
            block.BlockId,
            block.SortNo,
            block.Kind,
            block.Required,
            block.IsTextAnswer && attempt.Mode != "EnVi" ? null : block.TextEn,
            block.IsTextAnswer && attempt.Mode == "EnVi" ? null : block.TextVi,
            block.AssetId,
            block.SenseId,
            block.SoundId,
            block.StartMs,
            block.EndMs,
            block
                .Options?.Select(option => new AttemptChoiceView(
                    option.ChoiceNo,
                    option.Label
                ))
                .ToArray()
                ?? [],
            result?.DraftText,
            result?.AnswerText,
            result?.ChoiceNo,
            result?.PositionMs,
            result?.TryCount ?? 0,
            answered,
            hide ? null : result?.IsCorrect,
            !hide && result?.HintUsed == true ? block.Hint : null,
            solution ? block.Solution(attempt.Mode) : null,
            !hide && answered ? block.Explanation : null
        );
    }
}
