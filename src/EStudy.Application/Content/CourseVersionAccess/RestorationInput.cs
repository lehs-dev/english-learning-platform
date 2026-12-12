namespace EStudy.Application.Content;

public sealed record RestorationInput(
    Guid ExpectedAccountId,
    Guid Revision,
    Guid BlockId,
    string? Reason
);
