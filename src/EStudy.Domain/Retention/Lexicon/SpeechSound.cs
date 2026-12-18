using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Lexicon;

public sealed class SpeechSound
{
    private SpeechSound() { }

    public long Id { get; private set; }
    public string Accent { get; private set; } = null!;
    public string Symbol { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public short GridRow { get; private set; }
    public short GridCol { get; private set; }
    public string? GuideVi { get; private set; }
    public long? AudioId { get; private set; }
    public long? ExampleSenseId { get; private set; }

    public static SpeechSound Create(
        string accent,
        string symbol,
        string category,
        short gridRow,
        short gridCol,
        string? guideVi = null,
        long? audioId = null,
        long? exampleSenseId = null
    )
    {
        if (
            accent is not ("UK" or "US")
            || gridRow < 1
            || gridCol < 1
            || audioId is <= 0
            || exampleSenseId is <= 0
        )
            throw new DomainException(
                "lexicon.invalid_sound",
                "Invalid accent, grid position, sample audio or meaning."
            );
        return new SpeechSound
        {
            Accent = accent,
            Symbol = LexiconText.Require(symbol, 40),
            Category = LexiconText.Require(category, 80),
            GridRow = gridRow,
            GridCol = gridCol,
            GuideVi = LexiconText.Optional(guideVi, 1800),
            AudioId = audioId,
            ExampleSenseId = exampleSenseId,
        };
    }
}
