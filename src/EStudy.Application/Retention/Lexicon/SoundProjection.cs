namespace EStudy.Application.Retention.Lexicon;

public sealed record SoundProjection(
    long Id,
    string Accent,
    string Symbol,
    string Category,
    short GridRow,
    short GridCol,
    string? GuideVi,
    long? AudioId,
    long? ExampleSenseId
);
