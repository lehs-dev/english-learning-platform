namespace EStudy.Application.Retention;

// Each ID denotes one canonical sense, not a spelling shared by several senses.
public sealed record DictionarySense(
    Guid EntryId,
    string LanguageCode,
    string DisplayTerm,
    string NormalizedTerm,
    string SenseKey,
    string Meaning,
    string? PartOfSpeech,
    string? Ipa,
    string? Example,
    string Source,
    string LicenseCode,
    string Attribution,
    string LicenseEvidence,
    DictionaryAudio? Audio
);
