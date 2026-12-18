using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Lexicon;

public sealed class WordSense
{
    private WordSense() { }

    public long Id { get; private set; }
    public long EntryId { get; private set; }
    public short SenseNo { get; private set; }
    public byte Cefr { get; private set; }
    public string MeaningVi { get; private set; } = null!;
    public string? ExplanationVi { get; private set; }
    public string? DefinitionEn { get; private set; }

    public static WordSense Create(
        long entryId,
        short senseNo,
        byte cefr,
        string meaningVi,
        string? explanationVi = null,
        string? definitionEn = null
    )
    {
        if (entryId <= 0 || senseNo < 1 || cefr is < 1 or > 6)
            throw new DomainException(
                "lexicon.invalid_sense",
                "Choose an entry, positive sense number and CEFR level 1 to 6."
            );
        return new WordSense
        {
            EntryId = entryId,
            SenseNo = senseNo,
            Cefr = cefr,
            MeaningVi = LexiconText.Require(meaningVi, 350),
            ExplanationVi = LexiconText.Optional(explanationVi, 2000),
            DefinitionEn = LexiconText.Optional(definitionEn, 1200),
        };
    }
}
