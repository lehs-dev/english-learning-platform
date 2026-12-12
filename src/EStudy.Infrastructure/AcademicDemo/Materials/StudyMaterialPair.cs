namespace EStudy.Infrastructure.AcademicDemo;

public sealed record StudyMaterialPair(
    string? En,
    string? Vi,
    string[]? Alternates = null
);
