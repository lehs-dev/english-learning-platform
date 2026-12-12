namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record DemoQuizQuestion(
    string Prompt,
    string[] Options,
    int CorrectIndex,
    string? Explanation = null
);
