using EStudy.Domain.Retention.Lexicon;

namespace EStudy.Application.Retention.Lexicon;

public sealed record DictionaryWord(
    long Id,
    string Headword,
    string PartOfSpeech,
    short Variant,
    string? FamilyKey,
    long? BaseEntryId,
    string? PastSimple,
    string? PastParticiple,
    string? IpaUk,
    string? IpaUs,
    long? AudioUkId,
    long? AudioUsId,
    IReadOnlyList<WordSense> Senses,
    IReadOnlyList<WordUsage> Usages,
    IReadOnlyList<Affix> Affixes
);
