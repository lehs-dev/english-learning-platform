namespace EStudy.Application.Identity.Accounts;

public sealed record CreateAdminAccountRequest(
    Guid ExpectedAccountId,
    string? Kind,
    string? Name,
    string? Email,
    string? Password,
    string? ConfirmPassword,
    Guid? LinkedLearnerId
);
