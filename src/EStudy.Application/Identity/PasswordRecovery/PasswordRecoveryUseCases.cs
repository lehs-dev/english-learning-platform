using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed class PasswordRecoveryUseCases(
    IPasswordRecoveryAccess access,
    IPasswordRecoveryDelivery delivery
)
{
    public async Task RequestAsync(string? email, CancellationToken ct)
    {
        var reset = await access.RequestResetAsync(
            IdentityInput.ValidateEmail(email),
            ct
        );
        // Unknown, ineligible and throttled accounts receive the same HTTP response.
        if (reset is not null)
            await delivery.SendResetLinkAsync(reset, ct);
    }

    public async Task ResetAsync(PasswordResetInput input, CancellationToken ct)
    {
        var password = IdentityInput.ValidatePassword(
            input.NewPassword,
            input.ConfirmPassword
        );
        if (
            input.UserId == Guid.Empty
            || string.IsNullOrWhiteSpace(input.Token)
            || input.Token.Length > 4096
        )
            throw InvalidReset();

        var email = await access.ResetAsync(
            input.UserId,
            input.Token,
            password,
            ct
        );
        if (email is null)
            throw InvalidReset();
        await delivery.SendChangedNoticeAsync(email, ct);
    }

    private static UseCaseException InvalidReset() =>
        new(
            400,
            "identity.invalid_reset",
            "Reset link is invalid, expired or already used. Request a new link."
        );
}
