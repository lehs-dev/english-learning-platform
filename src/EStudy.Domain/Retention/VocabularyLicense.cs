namespace EStudy.Domain.Retention;

public sealed record VocabularyLicense(
    string Source,
    string Code,
    string Attribution,
    string Evidence
);
