namespace EStudy.Application.Identity;

public sealed record AdminMfaStartInput(
    string Operation,
    string? Password,
    Guid ExpectedAccountId
);
