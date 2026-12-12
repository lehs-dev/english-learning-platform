using System.Security.Cryptography;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class AdminMfaService(
    StudyDbContext db,
    MfaSessionContext sessionContext,
    UserManager<IdentityUser<Guid>> users,
    IDataProtectionProvider protection,
    GovernanceAuthority authority,
    TimeProvider clock
) : IAdminMfa
{
    public async Task<AdminMfaStatus> StatusAsync(CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var (ticket, _, epoch) = await RequireCurrentAsync(ct);
        var factor = await db.Set<AdminMfaFactor>()
            .AsNoTracking()
            .AnyAsync(x => x.UserId == ticket.UserId, ct);
        var row = await db.Set<AdminMfaSession>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.SessionId == ticket.SessionId, ct);
        var status = Describe(factor, row, ticket, epoch, clock.GetUtcNow());
        await tx.CommitAsync(ct);
        return status;
    }

    public async Task<AdminMfaChallengeView> StartAsync(
        AdminMfaStartInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var (ticket, user, epoch) = await RequireCurrentAsync(ct);
        if (ticket.UserId != input.ExpectedAccountId)
            throw Changed();
        var now = clock.GetUtcNow();
        var factor = await db.Set<AdminMfaFactor>()
            .AsNoTracking()
            .AnyAsync(x => x.UserId == user.Id, ct);
        var mode = input.Operation;
        if (
            mode is not ("Enroll" or "Rotate" or "Verify")
            || (mode == "Enroll" ? factor : !factor)
        )
            throw new UseCaseException(
                409,
                "identity.mfa_state_changed",
                "Refresh MFA status."
            );
        var throttle = await ThrottleAsync(user.Id, ct);
        if (throttle.Limited(now))
            throw Limited();
        var row = await db.Set<AdminMfaSession>()
            .SingleOrDefaultAsync(x => x.SessionId == ticket.SessionId, ct);
        if (
            row is not null
            && (row.RevokedAt is not null || row.UserId != ticket.UserId)
        )
            throw Changed();
        if (
            mode != "Verify"
            && (
                string.IsNullOrEmpty(input.Password)
                || input.Password.Length > 1024
                || users.PasswordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash!,
                    input.Password
                ) == PasswordVerificationResult.Failed
            )
        )
        {
            await FailedAsync(throttle, ticket.UserId, now, tx, ct);
            throw InvalidCode();
        }
        if (row is null)
        {
            row = new(ticket.SessionId, ticket.UserId, ticket.Stamp, epoch);
            db.Set<AdminMfaSession>().Add(row);
        }
        else if (!row.Matches(ticket.UserId, ticket.Stamp, epoch))
            row.Rebind(ticket.Stamp, epoch);

        byte[]? seed =
            mode == "Verify" ? null : RandomNumberGenerator.GetBytes(20);
        var challenge = Guid.NewGuid();
        try
        {
            row.Start(
                challenge,
                mode,
                now,
                seed is null ? null : Protect(user.Id, seed),
                mode != "Verify"
            );
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(
                challenge,
                row.ChallengeExpiresAt!.Value,
                seed is null ? null : TotpCodes.EncodeBase32(seed)
            );
        }
        finally
        {
            if (seed is not null)
                CryptographicOperations.ZeroMemory(seed);
        }
    }

    public async Task<AdminMfaVerified> VerifyAsync(
        AdminMfaVerifyInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var (ticket, user, epoch) = await RequireCurrentAsync(ct);
        if (ticket.UserId != input.ExpectedAccountId)
            throw Changed();
        var now = clock.GetUtcNow();
        var row = await db.Set<AdminMfaSession>()
            .SingleOrDefaultAsync(x => x.SessionId == ticket.SessionId, ct);
        if (
            row is null
            || !row.Matches(ticket.UserId, ticket.Stamp, epoch)
            || row.ChallengeId != input.ChallengeId
            || row.ChallengeExpiresAt is not { } expires
            || expires <= now
        )
            throw new UseCaseException(
                409,
                "identity.mfa_challenge_expired",
                "Start a new MFA challenge."
            );
        var throttle = await ThrottleAsync(user.Id, ct);
        if (throttle.Limited(now))
            throw Limited();
        var factor = await db.Set<AdminMfaFactor>()
            .SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        string[]? recovery = null;
        var mode = row.ChallengeKind;
        bool accepted;
        if (mode == "Verify")
        {
            accepted =
                factor is not null
                && Consume(factor, input.Method, input.Code, now);
        }
        else
        {
            if (
                mode is not ("Enroll" or "Rotate")
                || row.PasswordVerifiedAt is not { } passwordAt
                || passwordAt.AddMinutes(5) <= now
                || row.PendingProtectedSecret is not { } pending
                || (mode == "Enroll" ? factor is not null : factor is null)
            )
                throw new UseCaseException(
                    409,
                    "identity.mfa_state_changed",
                    "Start a new MFA challenge."
                );

            var newStep = Match(user.Id, pending, input.Code, now, -1);
            // Do not consume the old factor until the new factor has verified.
            accepted =
                (input.Method is null or "totp")
                && newStep.HasValue
                && (
                    mode == "Enroll"
                    || Consume(factor!, input.OldMethod, input.OldCode, now)
                );
            if (accepted)
            {
                if (factor is null)
                {
                    factor = new(user.Id);
                    db.Set<AdminMfaFactor>().Add(factor);
                }
                recovery = factor.Replace(pending, newStep!.Value, now);
                await AuthorizationEpochs.AdvanceAsync(db, [user.Id], ct);
                // The epoch row may have been created or updated in this transaction.
                epoch = db.Set<AccountGovernanceState>()
                    .Local.Single(x => x.UserId == user.Id)
                    .AuthorizationEpoch;
            }
        }

        if (!accepted)
        {
            await FailedAsync(throttle, user.Id, now, tx, ct);
            throw InvalidCode();
        }
        row.IssueProof(epoch, now, ticket.ExpiresAt);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    user.Id,
                    mode switch
                    {
                        "Enroll" => "identity.mfa.enroll",
                        "Rotate" => "identity.mfa.rotate",
                        _ => "identity.mfa.verify",
                    },
                    "Account",
                    user.Id,
                    now,
                    Guid.NewGuid(),
                    new
                    {
                        method = mode == "Verify" && input.Method == "recovery"
                            ? "recovery"
                            : "totp",
                    }
                )
            );
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(Describe(true, row, ticket, epoch, now), recovery);
    }

    public async Task<AdminMfaStatus> RequireWorkspaceAsync(
        bool sensitive,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.AdminAccess,
            false,
            sensitive,
            ct
        );
        await tx.CommitAsync(ct);
        return new(
            true,
            true,
            actor.Proof.ExpiresAt,
            actor.Proof.StepUpAt is { } at
                && at.AddMinutes(5) > clock.GetUtcNow()
        );
    }

    public async Task RevokeCurrentAsync(CancellationToken ct)
    {
        var ticket = await sessionContext.ReadAsync();
        if (ticket is null)
            return;
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var row = await db.Set<AdminMfaSession>()
            .SingleOrDefaultAsync(
                x =>
                    x.SessionId == ticket.SessionId
                    && x.UserId == ticket.UserId,
                ct
            );
        if (row is not null)
        {
            row.Revoke(clock.GetUtcNow());
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    private async Task<(
        MfaSessionIdentity Ticket,
        IdentityUser<Guid> User,
        long Epoch
    )> RequireCurrentAsync(CancellationToken ct)
    {
        var ticket = await sessionContext.ReadAsync() ?? throw Changed();
        var user = await db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ticket.UserId, ct);
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == ticket.UserId, ct);
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || user is null
            || state is null
            || !user.EmailConfirmed
            || string.IsNullOrEmpty(user.PasswordHash)
            || user.SecurityStamp != ticket.Stamp
            || user.LockoutEnabled && user.LockoutEnd > clock.GetUtcNow()
            || state.AccountKind == "Teacher"
            || state.ActivationState != "Active"
            || state.ActivatedAt is null
            || state.IsSuspended
            || !(
                (
                    await CurrentIdentityGrants.ReadGovernanceAsync(
                        db,
                        ticket.UserId,
                        ct
                    )
                ).Contains(Permissions.AdminAccess)
            )
        )
            throw GovernanceAuthority.Denied();
        return (
            ticket,
            user,
            await AuthorizationEpochs.ReadAsync(db, ticket.UserId, ct)
        );
    }

    private async Task<AdminMfaThrottle> ThrottleAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var throttle = await db.Set<AdminMfaThrottle>()
            .SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (throttle is null)
        {
            throttle = new(userId);
            db.Set<AdminMfaThrottle>().Add(throttle);
        }
        return throttle;
    }

    private async Task FailedAsync(
        AdminMfaThrottle throttle,
        Guid actorId,
        DateTimeOffset now,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx,
        CancellationToken ct
    )
    {
        throttle.Failed(now);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    "identity.mfa.denied",
                    "Account",
                    actorId,
                    now,
                    Guid.NewGuid(),
                    new { reason = "invalid_credential" },
                    "Denied"
                )
            );
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private IDataProtector Protector(Guid userId) =>
        protection.CreateProtector(
            "EStudy.AdminMfa.Totp.v1",
            userId.ToString("D")
        );

    private string Protect(Guid userId, byte[] secret) =>
        Convert.ToBase64String(Protector(userId).Protect(secret));

    private long? Match(
        Guid userId,
        string encrypted,
        string? code,
        DateTimeOffset now,
        long previous
    )
    {
        var raw = Protector(userId)
            .Unprotect(Convert.FromBase64String(encrypted));
        try
        {
            return TotpCodes.Match(raw, code, now, previous);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(raw);
        }
    }

    private bool Consume(
        AdminMfaFactor factor,
        string? method,
        string? code,
        DateTimeOffset now
    )
    {
        if (method == "recovery")
            return factor.ConsumeRecovery(code, now);
        if (method is not (null or "totp"))
            return false;
        var step = Match(
            factor.UserId,
            factor.ProtectedSecret,
            code,
            now,
            factor.LastAcceptedStep
        );
        if (!step.HasValue)
            return false;
        factor.ConsumeStep(step.Value, now);
        return true;
    }

    private static AdminMfaStatus Describe(
        bool enrolled,
        AdminMfaSession? row,
        MfaSessionIdentity ticket,
        long epoch,
        DateTimeOffset now
    )
    {
        var valid =
            enrolled
            && row is not null
            && row.Matches(ticket.UserId, ticket.Stamp, epoch)
            && row.ProofIssuedAt is { } issued
            && issued <= now
            && row.ProofExpiresAt is { } expires
            && expires > now
            && expires <= ticket.ExpiresAt
            && expires <= issued.AddHours(8);
        return new(
            enrolled,
            valid,
            valid ? row!.ProofExpiresAt : null,
            valid
                && row!.StepUpAt is { } step
                && step <= now
                && step.AddMinutes(5) > now
        );
    }

    private static UseCaseException Changed() =>
        new(401, "identity.invalid_session", "Sign in again.");

    private static UseCaseException Limited() =>
        new(
            429,
            "identity.mfa_rate_limited",
            "Too many attempts. Try again later."
        );

    private static UseCaseException InvalidCode() =>
        new(403, "identity.mfa_invalid_credential", "Verification failed.");
}
