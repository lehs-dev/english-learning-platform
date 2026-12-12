using EStudy.Application.Identity.Administration;

internal sealed record UpdateAccountSuspensionRequest(
    Guid ExpectedAccountId,
    Guid Revision,
    bool Suspend,
    string Reason
);
