using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Lexicon;

public sealed class WordUsage
{
    private WordUsage() { }

    public long Id { get; private set; }
    public long SenseId { get; private set; }
    public string Kind { get; private set; } = null!;
    public string TextEn { get; private set; } = null!;
    public string? TextVi { get; private set; }
    public short SortNo { get; private set; }
    public long? RelatedSenseId { get; private set; }

    public static WordUsage Create(
        long senseId,
        string kind,
        string textEn,
        string? textVi,
        short sortNo,
        long? relatedSenseId = null
    )
    {
        if (
            senseId <= 0
            || sortNo < 1
            || relatedSenseId is <= 0
            || relatedSenseId == senseId
            || kind
                is not ("Example" or "Collocation" or "Synonym" or "Antonym")
        )
            throw new DomainException(
                "lexicon.invalid_usage",
                "Invalid usage, related meaning or position."
            );
        return new WordUsage
        {
            SenseId = senseId,
            Kind = kind,
            TextEn = LexiconText.Require(textEn, 900),
            TextVi = LexiconText.Optional(textVi, 900),
            SortNo = sortNo,
            RelatedSenseId = relatedSenseId,
        };
    }
}
