namespace EStudy.Application.Identity;

public interface IRegistrationAccess
{
    Task<EmailConfirmation?> RegisterLearnerAsync(
        LearnerRegistration input,
        CancellationToken ct
    );
    Task<EmailConfirmation?> GetConfirmationAsync(
        string email,
        CancellationToken ct
    );
    Task<bool> ConfirmEmailAsync(
        Guid userId,
        string token,
        CancellationToken ct
    );
}
