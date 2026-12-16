namespace EStudy.Application.Identity.Accounts;

public sealed record AccountCredentialsRequest(
    string? Email,
    string? Password,
    string? Portal,
    bool RememberMe = false
);
