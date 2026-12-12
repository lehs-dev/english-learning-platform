namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record QuestionSelection(
    int Count,
    string? MinLevel,
    string? MaxLevel,
    Guid[]? ExcludeIds = null
);
