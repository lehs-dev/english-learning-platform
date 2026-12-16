namespace EStudy.Infrastructure.Development.Seeding;

internal sealed record DemoQuizQuestion(
    string Prompt,
    string[] Options,
    int CorrectIndex,
    string? Explanation = null
);
