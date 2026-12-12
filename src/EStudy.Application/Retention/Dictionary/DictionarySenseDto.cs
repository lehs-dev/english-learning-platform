namespace EStudy.Application.Retention;

// Evidence references can be internal documents; do not serialize them to the client.
public sealed record DictionarySenseDto(
    Guid Id,
    string LanguageCode,
    string SenseKey,
    string DisplayTerm,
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
