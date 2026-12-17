using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Lexicon;

public sealed class Affix
{
    private Affix() { }

    public long Id { get; private set; }
    public string Kind { get; private set; } = null!;
    public string Form { get; private set; } = null!;
    public string MeaningVi { get; private set; } = null!;

    public static Affix Create(string kind, string form, string meaningVi)
    {
        if (kind is not ("Prefix" or "Suffix"))
            throw new DomainException(
                "lexicon.invalid_affix",
                "Choose a prefix or suffix."
            );
        return new Affix
        {
            Kind = kind,
            Form = LexiconText.Require(form, 40),
            MeaningVi = LexiconText.Require(meaningVi, 400),
        };
    }
}
