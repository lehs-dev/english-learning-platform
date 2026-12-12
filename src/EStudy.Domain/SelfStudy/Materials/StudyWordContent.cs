namespace EStudy.Domain.SelfStudy.Materials;

public sealed record StudyWordContent(
    string? Term,
    string? Meaning,
    string? PartOfSpeech,
    string? Ipa,
    string? Example,
    string? ExampleTranslation
);
