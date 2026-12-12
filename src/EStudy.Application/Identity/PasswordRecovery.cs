using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed record PasswordResetInput(Guid UserId, string? Token, string? NewPassword, string? ConfirmPassword);
public sealed record PasswordResetLink(Guid UserId, string Email, string Token);

public interface IPasswordRecoveryAccess
{
    Task<PasswordResetLink?> RequestResetAsync(string email, CancellationToken ct);
    // Success returns only the destination for the password-changed notice, after Identity commits.
    Task<string?> ResetAsync(Guid userId, string token, string password, CancellationToken ct);
}

public interface IPasswordRecoveryDelivery
{
    Task SendResetLinkAsync(PasswordResetLink reset, CancellationToken ct);
    Task SendChangedNoticeAsync(string email, CancellationToken ct);
}

public sealed class PasswordRecoveryUseCases(IPasswordRecoveryAccess access, IPasswordRecoveryDelivery delivery)
{
    public async Task RequestAsync(string? email, CancellationToken ct)
    {
        var reset = await access.RequestResetAsync(IdentityInput.ValidateEmail(email), ct);
        // Unknown, ineligible and throttled accounts receive the same HTTP response.
        if (reset is not null)
            await delivery.SendResetLinkAsync(reset, ct);
    }

    public async Task ResetAsync(PasswordResetInput input, CancellationToken ct)
    {
        var password = IdentityInput.ValidatePassword(input.NewPassword, input.ConfirmPassword);
        if (input.UserId == Guid.Empty || string.IsNullOrWhiteSpace(input.Token) || input.Token.Length > 4096)
            throw InvalidReset();

        var email = await access.ResetAsync(input.UserId, input.Token, password, ct);
        if (email is null)
            throw InvalidReset();
        await delivery.SendChangedNoticeAsync(email, ct);
    }

    private static UseCaseException InvalidReset() =>
        new(400, "identity.invalid_reset", "Reset link is invalid, expired or already used. Request a new link.");
}
