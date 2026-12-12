using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed record TeacherRecoveryInput(Guid ExpectedAccountId, string? Email, string? Password);
public sealed record TeacherRecoveryConfirmInput(Guid ExpectedAccountId, string? Email, string? Token);
public sealed record TeacherRecoveryLink(Guid UserId, string Email, string Token);
public interface ITeacherRecoveryStore
{
    Task<TeacherRecoveryLink?> BeginAsync(Guid expectedAccountId, string email, string password, CancellationToken ct);
    Task ConfirmAsync(Guid expectedAccountId, string email, string token, CancellationToken ct);
}
public interface ITeacherRecoveryDelivery
{
    Task SendTeacherRecoveryAsync(TeacherRecoveryLink link, CancellationToken ct);
}
public sealed class TeacherRecoveryUseCases(ITeacherRecoveryStore store, ITeacherRecoveryDelivery delivery)
{
    public async Task BeginAsync(TeacherRecoveryInput input, CancellationToken ct)
    {
        var email = IdentityInput.ValidateEmail(input.Email);
        if (input.Password is not { Length: >= 8 and <= 128 })
            throw new UseCaseException(400, "identity.invalid_password", "Current Teacher password required.");
        var link = await store.BeginAsync(input.ExpectedAccountId, email, input.Password, ct);
        if (link is not null)
            await delivery.SendTeacherRecoveryAsync(link, ct);
    }
    public Task ConfirmAsync(TeacherRecoveryConfirmInput input, CancellationToken ct)
    {
        var email = IdentityInput.ValidateEmail(input.Email);
        if (input.Token is not { Length: > 0 and <= 4096 })
            throw new UseCaseException(400, "identity.invalid_confirmation", "Confirmation is invalid or expired.");
        return store.ConfirmAsync(input.ExpectedAccountId, email, input.Token, ct);
    }
}
