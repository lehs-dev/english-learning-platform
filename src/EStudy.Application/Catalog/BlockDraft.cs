namespace EStudy.Application.Catalog;

public sealed record BlockDraft(
    string Kind,
    string? TextEn = null,
    string? TextVi = null,
    long? AssetId = null,
    IReadOnlyList<ChoiceDraft>? Choices = null,
    bool Required = true,
    long? SenseId = null,
    long? SoundId = null,
    string? Unit = null,
    int? StartMs = null,
    int? EndMs = null,
    string? Hint = null,
    string? Explanation = null,
    IReadOnlyList<string>? AcceptedAnswers = null
);
