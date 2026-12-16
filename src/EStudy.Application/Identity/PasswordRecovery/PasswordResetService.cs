using EStudy.Application.Identity.Access;
using EStudy.Application.Identity.Accounts;

namespace EStudy.Application.Identity;

public sealed class PasswordResetService(
    IPasswordResetCredentials credentials,
    IIdentityAccountFacts accounts,
    TeacherCredentialAccess teachers,
    IRecoveryAttemptLimiter limiter,
    IIdentityTokenCodec tokens,
    IAccountUnitOfWork unitOfWork
) : IPasswordRecoveryAccess
{
    public async Task<PasswordResetLink?> RequestResetAsync(
        string email,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var user = await credentials.LoadByEmailAsync(email, ct);
        if (
            user is null
            || !await EligibleAsync(user, ct)
            || !limiter.TryAcquire(user.Id)
        )
            return null;
        var token = await credentials.GenerateResetTokenAsync(user.Id, ct);
        return new(user.Id, user.Email!, tokens.Encode(token));
    }

    public async Task<string?> ResetAsync(
        Guid userId,
        string token,
        string password,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var decoded = tokens.Decode(token);
        if (decoded is null)
            return null;
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var user = await credentials.LoadByIdAsync(userId, ct);
        if (user is null || !await EligibleAsync(user, ct))
            return null;
        if (
            !await credentials.ResetPasswordAsync(
                user.Id,
                decoded,
                password,
                ct
            )
        )
            return null;
        await unitOfWork.AdvanceAuthorizationAsync(user.Id, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return user.Email;
    }

    private async Task<bool> EligibleAsync(
        IdentityCredentialSnapshot user,
        CancellationToken ct
    )
    {
        if (string.IsNullOrEmpty(user.Email) || !user.EmailConfirmed)
            return false;
        var state = await accounts.LoadStateAsync(user.Id, ct);
        return state?.AccountKind == "Teacher"
            ? await teachers.IsEligibleAsync(user, state, ct)
            : AccountEligibilityPolicy.AllowsLearnerPasswordReset(state);
    }
}
