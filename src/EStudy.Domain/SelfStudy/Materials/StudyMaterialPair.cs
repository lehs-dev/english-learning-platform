namespace EStudy.Domain.SelfStudy.Materials;

public sealed record StudyMaterialPair(
    string? En,
    string? Vi,
    string[]? Alternates = null
);
