namespace EStudy.Infrastructure.AcademicDemo;

public sealed record StudyMaterialQuestion(
    string? Prompt,
    string[]? Options,
    string? Correct,
    string? Explanation
);
