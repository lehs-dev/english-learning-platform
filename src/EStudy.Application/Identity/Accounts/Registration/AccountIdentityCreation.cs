namespace EStudy.Application.Identity.Accounts.Registration;

public sealed record AccountIdentityCreation(
    Guid Id,
    string UserName,
    string Email,
    bool EmailConfirmed,
    bool LockoutEnabled
);
