using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed class RegistrationUseCases(
    IRegistrationAccess access,
    IConfirmationDelivery delivery
)
{
    public async Task RegisterAsync(
        RegistrationInput input,
        CancellationToken ct
    )
    {
        var email = IdentityInput.ValidateEmail(input.Email);
        var password = IdentityInput.ValidatePassword(
            input.Password,
            input.ConfirmPassword
        );
        var name = input.DisplayName?.Trim();
        if (name is { Length: > 40 } || (name?.Any(char.IsControl) ?? false))
            throw new UseCaseException(
                400,
                "identity.invalid_display_name",
                "Display name must be at most 40 characters."
            );
        var result = await access.RegisterLearnerAsync(
            new(email, password, string.IsNullOrEmpty(name) ? null : name),
            ct
        );
        if (result is not null)
            await delivery.SendAsync(result, ct);
    }

    public async Task ResendAsync(string? email, CancellationToken ct)
    {
        var confirmation = await access.GetConfirmationAsync(
            IdentityInput.ValidateEmail(email),
            ct
        );
        if (confirmation is not null)
            await delivery.SendAsync(confirmation, ct);
    }

    public async Task ConfirmAsync(
        Guid userId,
        string? token,
        CancellationToken ct
    )
    {
        if (
            userId == Guid.Empty
            || string.IsNullOrWhiteSpace(token)
            || token.Length > 4096
            || !await access.ConfirmEmailAsync(userId, token, ct)
        )
            throw new UseCaseException(
                400,
                "identity.invalid_confirmation",
                "Confirmation link is invalid or expired. Request a new link."
            );
    }
}
