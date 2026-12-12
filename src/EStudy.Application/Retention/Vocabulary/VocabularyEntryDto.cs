namespace EStudy.Application.Retention;

public sealed record VocabularyEntryDto(
    Guid Id,
    string LanguageCode,
    string SenseKey,
    string DisplayTerm,
    string NormalizedTerm,
    string Meaning,
    string? PartOfSpeech,
    string? Ipa,
    string? Example,
    string Source,
    string LicenseCode,
    string Attribution,
    string? AudioUrl,
    string? AudioAccent,
    string? AudioSource,
    string? AudioLicenseCode,
    string? AudioAttribution
);
