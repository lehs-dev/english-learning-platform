namespace EStudy.Application.Identity.Accounts;

public sealed record UnlockAccountRequest(
    Guid ExpectedAccountId,
    Guid Revision,
    string? Reason
);
