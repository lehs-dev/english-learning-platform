namespace EStudy.Application.Retention;

public sealed record DictionaryAudio(
    string Path,
    string Accent,
    string Source,
    string Attribution,
    string LicenseCode,
    string LicenseEvidence
);
