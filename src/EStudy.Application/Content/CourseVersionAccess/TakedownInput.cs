namespace EStudy.Application.Content;

public sealed record TakedownInput(
    Guid ExpectedAccountId,
    Guid Revision,
    string? Reason,
    string? RequestKey
);
