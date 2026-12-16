namespace EStudy.Domain.SelfStudy.Materials;

public sealed record StudyMaterialQuestion(
    string? Prompt,
    string[]? Options,
    string? Correct,
    string? Explanation
);
