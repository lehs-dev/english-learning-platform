namespace EStudy.Infrastructure.AcademicDemo;

public sealed record StudyMaterialContent(
    string? Title,
    string? Level = null,
    string? Topic = null,
    string? Body = null,
    string? Symbol = null,
    string[]? Examples = null,
    string[]? Notes = null,
    StudyMaterialPair[]? Pairs = null,
    StudyMaterialQuestion[]? Questions = null,
    string? MediaKey = null,
    StudyWordContent? Word = null
);
