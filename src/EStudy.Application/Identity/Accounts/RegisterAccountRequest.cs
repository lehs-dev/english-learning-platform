namespace EStudy.Application.Identity.Accounts;

public sealed record RegisterAccountRequest(
    string? Name,
    string? Email,
    string? Password,
    string? ConfirmPassword
);
