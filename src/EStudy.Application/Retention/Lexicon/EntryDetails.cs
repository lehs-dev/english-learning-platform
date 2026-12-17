namespace EStudy.Application.Retention.Lexicon;

public sealed record EntryDetails(
    string? FamilyKey,
    long? BaseEntryId,
    string? PastSimple,
    string? PastParticiple,
    string? SourceNote,
    string? IpaUk,
    string? IpaUs,
    long? AudioUkId,
    long? AudioUsId
);
