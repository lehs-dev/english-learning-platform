using EStudy.Application.Common;
using EStudy.Application.Identity.Access;
using EStudy.Application.Identity.Accounts;

namespace EStudy.Application.Identity;

public sealed class TeacherRecoverySetupService(
    ITeacherRecoveryCredentials credentials,
    IIdentityAccountFacts accounts,
    TeacherCredentialAccess teachers,
    IRecoveryAttemptLimiter limiter,
    IIdentityTokenCodec tokens,
    IAccountUnitOfWork unitOfWork,
    TimeProvider clock
)
{
    public async Task<TeacherRecoveryLink?> BeginAsync(
        Guid expectedAccountId,
        string email,
        string password,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var user = await RequireTeacherAsync(expectedAccountId, ct);
        if (user.Email is not null || user.EmailConfirmed)
            throw Conflict();
        if (!limiter.TryAcquire(user.Id))
            throw new UseCaseException(
                429,
                "identity.recovery_rate_limited",
                "Try again later."
            );
        if (!await credentials.VerifyPasswordAsync(user.Id, password, ct))
        {
            if (!await credentials.RecordFailedPasswordAsync(user.Id, ct))
                throw Conflict();
            await transaction.CommitAsync(ct);
            throw new UseCaseException(
                403,
                "identity.reauthentication_failed",
                "Current Teacher password required."
            );
        }
        if (await credentials.EmailExistsAsync(email, ct))
            return null;
        var token = await credentials.GenerateEmailChangeTokenAsync(
            user.Id,
            email,
            ct
        );
        await transaction.CommitAsync(ct);
        return new(user.Id, email, tokens.Encode(token));
    }

    public async Task ConfirmAsync(
        Guid expectedAccountId,
        string email,
        string token,
        CancellationToken ct
    )
    {
        var decoded = tokens.Decode(token) ?? throw Invalid();
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var user = await RequireTeacherAsync(expectedAccountId, ct);
        if (
            user.Email is not null
            || user.EmailConfirmed
            || await credentials.EmailExistsAsync(email, ct)
        )
            throw Invalid();
        if (!await credentials.ChangeEmailAsync(user.Id, email, decoded, ct))
            throw Invalid();
        await unitOfWork.AdvanceAuthorizationAsync(user.Id, ct);
        unitOfWork.AddAudit(
            new(
                user.Id,
                "teachers.recovery.verify",
                user.Id,
                clock.GetUtcNow(),
                Guid.NewGuid(),
                new Dictionary<string, object?>
                {
                    ["channel"] = "independent_email",
                }
            )
        );
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<IdentityCredentialSnapshot> RequireTeacherAsync(
        Guid expectedAccountId,
        CancellationToken ct
    )
    {
        var session = await credentials.ReadSessionAsync(ct)
            ?? throw AccountGovernanceAuthority.Denied();
        if (expectedAccountId != session.UserId)
            throw Conflict();
        var user = await credentials.LoadCurrentAsync(session.UserId, ct);
        var state = await accounts.ReadStateAsync(session.UserId, ct);
        if (
            user is null
            || state is null
            || user.SecurityStamp != session.Stamp
            || await credentials.IsLockedOutAsync(user.Id, ct)
            || !await teachers.IsEligibleAsync(user, state, ct)
        )
            throw AccountGovernanceAuthority.Denied();
        return user;
    }

    private static UseCaseException Conflict() =>
        new(
            409,
            "identity.recovery_conflict",
            "Recovery state changed or channel already verified."
        );

    private static UseCaseException Invalid() =>
        new(
            400,
            "identity.invalid_confirmation",
            "Confirmation is invalid or expired."
        );
}
