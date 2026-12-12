namespace EStudy.Application.Identity;

public interface IPasswordRecoveryAccess
{
    Task<PasswordResetLink?> RequestResetAsync(
        string email,
        CancellationToken ct
    );

    // Success returns only the destination for the password-changed notice, after Identity commits.
    Task<string?> ResetAsync(
        Guid userId,
        string token,
        string password,
        CancellationToken ct
    );
}
