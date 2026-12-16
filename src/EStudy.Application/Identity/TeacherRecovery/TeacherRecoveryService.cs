using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed class TeacherRecoveryService(
    TeacherRecoverySetupService setup,
    ITeacherRecoveryDelivery delivery
)
{
    public async Task BeginAsync(
        TeacherRecoveryInput input,
        CancellationToken ct
    )
    {
        var email = IdentityInput.ValidateEmail(input.Email);
        if (input.Password is not { Length: >= 8 and <= 128 })
            throw new UseCaseException(
                400,
                "identity.invalid_password",
                "Current Teacher password required."
            );
        var link = await setup.BeginAsync(
            input.ExpectedAccountId,
            email,
            input.Password,
            ct
        );
        if (link is not null)
            await delivery.SendTeacherRecoveryAsync(link, ct);
    }

    public Task ConfirmAsync(
        TeacherRecoveryConfirmInput input,
        CancellationToken ct
    )
    {
        var email = IdentityInput.ValidateEmail(input.Email);
        if (input.Token is not { Length: > 0 and <= 4096 })
            throw new UseCaseException(
                400,
                "identity.invalid_confirmation",
                "Confirmation is invalid or expired."
            );
        return setup.ConfirmAsync(
            input.ExpectedAccountId,
            email,
            input.Token,
            ct
        );
    }
}
