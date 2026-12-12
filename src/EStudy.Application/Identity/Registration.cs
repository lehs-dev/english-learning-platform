using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed record RegistrationInput(string? Email, string? Password, string? ConfirmPassword, string? DisplayName);
public sealed record LearnerRegistration(string Email, string Password, string? DisplayName);
public sealed record EmailConfirmation(Guid UserId, string Email, string Token);

public interface IRegistrationAccess
{
    Task<EmailConfirmation?> RegisterLearnerAsync(LearnerRegistration input, CancellationToken ct);
    Task<EmailConfirmation?> GetConfirmationAsync(string email, CancellationToken ct);
    Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken ct);
}

public interface IConfirmationDelivery
{
    Task SendAsync(EmailConfirmation confirmation, CancellationToken ct);
}

public sealed class RegistrationUseCases(IRegistrationAccess access, IConfirmationDelivery delivery)
{
    public async Task RegisterAsync(RegistrationInput input, CancellationToken ct)
    {
        var email = IdentityInput.ValidateEmail(input.Email);
        var password = IdentityInput.ValidatePassword(input.Password, input.ConfirmPassword);
        var name = input.DisplayName?.Trim();
        if (name is { Length: > 40 } || (name?.Any(char.IsControl) ?? false))
            throw new UseCaseException(400, "identity.invalid_display_name", "Display name must be at most 40 characters.");
        var result = await access.RegisterLearnerAsync(new(email, password, string.IsNullOrEmpty(name) ? null : name), ct);
        if (result is not null)
            await delivery.SendAsync(result, ct);
    }

    public async Task ResendAsync(string? email, CancellationToken ct)
    {
        var confirmation = await access.GetConfirmationAsync(IdentityInput.ValidateEmail(email), ct);
        if (confirmation is not null)
            await delivery.SendAsync(confirmation, ct);
    }

    public async Task ConfirmAsync(Guid userId, string? token, CancellationToken ct)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(token) || token.Length > 4096 ||
            !await access.ConfirmEmailAsync(userId, token, ct))
            throw new UseCaseException(400, "identity.invalid_confirmation", "Confirmation link is invalid or expired. Request a new link.");
    }
}
