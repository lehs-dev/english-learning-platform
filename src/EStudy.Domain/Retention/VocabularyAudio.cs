namespace EStudy.Domain.Retention;

public sealed record VocabularyAudio(
    Guid AssetId,
    string Accent,
    VocabularyLicense License
);
