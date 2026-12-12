namespace EStudy.Application.Identity.Accounts.Registration;

public sealed record AccountRegistrationDetails(
    string Name,
    string Email,
    string Password
);
