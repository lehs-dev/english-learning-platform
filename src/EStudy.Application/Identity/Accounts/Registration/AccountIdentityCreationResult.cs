namespace EStudy.Application.Identity.Accounts.Registration;

public enum AccountIdentityCreationResult
{
    Created,
    Duplicate,
    InvalidPassword,
    InvalidEmail,
    Failed,
}
