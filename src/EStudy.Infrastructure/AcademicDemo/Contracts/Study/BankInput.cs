namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record BankInput(
    string[]? Saved,
    WordSet[]? CustomSets,
    string[]? DictionaryHistory
);
