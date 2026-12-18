using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class LessonBlock
{
    private LessonBlock() { }

    public long Id { get; private set; }
    public long VersionId { get; private set; }
    public int SortNo { get; private set; }
    public string Kind { get; private set; } = null!;
    public bool Required { get; private set; }
    public string? TextEn { get; private set; }
    public string? TextVi { get; private set; }
    public long? AssetId { get; private set; }
    public long? SenseId { get; private set; }
    public long? SoundId { get; private set; }
    public string? Unit { get; private set; }
    public int? StartMs { get; private set; }
    public int? EndMs { get; private set; }
    public string? Hint { get; private set; }
    public string? Explanation { get; private set; }
    public string? AcceptedJson { get; private set; }

    internal static LessonBlock Create(
        long versionId,
        int sortNo,
        string kind,
        string? textEn,
        string? textVi,
        long? assetId,
        bool required,
        long? senseId,
        long? soundId,
        string? unit,
        int? startMs,
        int? endMs,
        string? hint,
        string? explanation,
        IReadOnlyList<string>? acceptedAnswers
    )
    {
        var en = CatalogRules.Optional(textEn, int.MaxValue, "English text");
        var vi = CatalogRules.Optional(textVi, int.MaxValue, "Vietnamese text");
        if (
            sortNo <= 0
            || assetId <= 0
            || senseId <= 0
            || soundId <= 0
            || (kind == "Sound") != soundId.HasValue
            || unit
                is not (null or "Word" or "Phrase" or "Sentence" or "Paragraph")
            || !(
                kind switch
                {
                    "Document" => en != null,
                    "Text" or "Quiz" => en != null || vi != null,
                    "Video" or "Audio" => assetId.HasValue,
                    "Typing" or "Translation" => en != null
                        && vi != null
                        && unit != null,
                    "Card" => senseId.HasValue,
                    "Sound" => soundId.HasValue,
                    _ => false,
                }
            )
        )
            throw new DomainException(
                "catalog.invalid_block",
                "The block is missing required material or references."
            );
        if (
            startMs.HasValue != endMs.HasValue
            || startMs < 0
            || endMs <= startMs
            || (startMs.HasValue && !assetId.HasValue)
        )
            throw new DomainException(
                "catalog.invalid_clip",
                "A clip needs an asset and ordered nonnegative bounds."
            );
        if (acceptedAnswers?.Any(string.IsNullOrWhiteSpace) == true)
            throw new DomainException(
                "catalog.invalid_answer",
                "Accepted answers cannot be blank."
            );
        return new LessonBlock
        {
            VersionId = versionId,
            SortNo = sortNo,
            Kind = kind,
            TextEn = en,
            TextVi = vi,
            AssetId = assetId,
            Required = required,
            SenseId = senseId,
            SoundId = soundId,
            Unit = unit,
            StartMs = startMs,
            EndMs = endMs,
            Hint = CatalogRules.Optional(hint, 800, "Hint"),
            Explanation = CatalogRules.Optional(
                explanation,
                1500,
                "Explanation"
            ),
            AcceptedJson = acceptedAnswers is { Count: > 0 }
                ? System.Text.Json.JsonSerializer.Serialize(acceptedAnswers)
                : null,
        };
    }

    public Choice AddChoice(short number, string label, bool isCorrect)
    {
        if (Kind != "Quiz")
            throw new DomainException(
                "catalog.invalid_choices",
                "Only quiz blocks may have choices."
            );
        return Choice.Create(Id, number, label, isCorrect);
    }

    internal void ValidateChoices(IReadOnlyList<Choice> choices)
    {
        if (
            Kind != "Quiz"
                ? choices.Count != 0
                : choices.Count < 2
                    || choices.Count(c => c.IsCorrect) != 1
                    || choices.Any(c => c.BlockId != Id)
                    || choices.Select(c => c.ChoiceNo).Distinct().Count()
                        != choices.Count
        )
            throw new DomainException(
                "catalog.invalid_choices",
                "A quiz needs at least two choices and exactly one correct answer."
            );
    }
}
