using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed class AdminMfaService(
    IAdminMfaIdentityContext identityContext,
    IAdminMfaStateStore store,
    IAdminMfaSecretProvider secrets,
    AccountGovernanceAuthority authority,
    TimeProvider clock
) : IAdminMfa
{
    public async Task<AdminMfaStatus> StatusAsync(CancellationToken ct)
    {
        await using var transaction = await store.BeginAsync(ct);
        var (identity, epoch) = await RequireCurrentAsync(ct);
        var enrolled = await store.HasFactorAsync(identity.UserId, ct);
        var session = await store.ReadSessionAsync(identity.SessionId, ct);
        var status = AdminMfaPolicy.Describe(
            enrolled,
            session,
            identity,
            epoch,
            clock.GetUtcNow()
        );
        await transaction.CommitAsync(ct);
        return status;
    }

    public async Task<AdminMfaChallengeView> StartAsync(
        AdminMfaStartInput input,
        CancellationToken ct
    )
    {
        await using var transaction = await store.BeginAsync(ct);
        var (identity, epoch) = await RequireCurrentAsync(ct);
        if (identity.UserId != input.ExpectedAccountId)
            throw Changed();

        var now = clock.GetUtcNow();
        var enrolled = await store.HasFactorAsync(identity.UserId, ct);
        AdminMfaPolicy.RequireOperation(input.Operation, enrolled);
        var failures = await store.GetOrCreateFailureHistoryAsync(
            identity.UserId,
            ct
        );
        AdminMfaPolicy.RequireAttemptAvailable(failures, now);
        var session = await store.LoadSessionAsync(identity.SessionId, ct);
        if (
            session is not null
            && (
                session.RevokedAt is not null
                || session.UserId != identity.UserId
            )
        )
            throw Changed();

        if (
            input.Operation != "Verify"
            && (
                string.IsNullOrEmpty(input.Password)
                || input.Password.Length > 1024
                || !await identityContext.VerifyPasswordAsync(
                    identity.UserId,
                    input.Password,
                    ct
                )
            )
        )
        {
            await PersistDeniedAttemptAsync(
                identity.UserId,
                now,
                transaction,
                ct
            );
            throw InvalidCode();
        }

        if (session is null)
            store.AddSession(identity, epoch);
        else if (!AdminMfaPolicy.Matches(session, identity, epoch))
            await store.RebindSessionAsync(
                identity.SessionId,
                identity.Stamp,
                epoch,
                ct
            );

        using var secret =
            input.Operation == "Verify"
                ? null
                : secrets.CreateEnrollment(identity.UserId);
        var challengeId = Guid.NewGuid();
        session = await store.StartChallengeAsync(
            identity.SessionId,
            challengeId,
            input.Operation,
            now,
            secret?.ProtectedSecret,
            input.Operation != "Verify",
            ct
        );
        await store.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        // Reveal the setup key only after its protected challenge has been committed.
        return new(
            challengeId,
            session.ChallengeExpiresAt!.Value,
            secret?.ReadSetupKey()
        );
    }

    public async Task<AdminMfaVerified> VerifyAsync(
        AdminMfaVerifyInput input,
        CancellationToken ct
    )
    {
        await using var transaction = await store.BeginAsync(ct);
        var (identity, epoch) = await RequireCurrentAsync(ct);
        if (identity.UserId != input.ExpectedAccountId)
            throw Changed();

        var now = clock.GetUtcNow();
        var session = AdminMfaPolicy.RequireChallenge(
            await store.LoadSessionAsync(identity.SessionId, ct),
            identity,
            epoch,
            input.ChallengeId,
            now
        );
        var failures = await store.GetOrCreateFailureHistoryAsync(
            identity.UserId,
            ct
        );
        AdminMfaPolicy.RequireAttemptAvailable(failures, now);
        var factor = await store.FindFactorAsync(identity.UserId, ct);
        string[]? recoveryCodes = null;
        var operation = session.ChallengeKind;
        bool accepted;
        if (operation == "Verify")
        {
            accepted =
                factor is not null
                && await ConsumeFactorAsync(
                    factor,
                    input.Method,
                    input.Code,
                    now,
                    ct
                );
        }
        else
        {
            var pendingSecret = AdminMfaPolicy.RequireEnrollmentChallenge(
                session,
                factor is not null,
                now
            );
            var newStep = secrets.MatchTotp(
                identity.UserId,
                pendingSecret,
                input.Code,
                now,
                -1
            );
            accepted = false;
            if ((input.Method is null or "totp") && newStep is { } verifiedStep)
            {
                // A failed new factor must never spend a recovery code from the old factor.
                accepted =
                    operation == "Enroll"
                    || factor is not null
                        && await ConsumeFactorAsync(
                            factor,
                            input.OldMethod,
                            input.OldCode,
                            now,
                            ct
                        );
                if (accepted)
                {
                    if (factor is null)
                        store.AddFactor(identity.UserId);
                    recoveryCodes = await store.ReplaceFactorAsync(
                        identity.UserId,
                        pendingSecret,
                        verifiedStep,
                        now,
                        ct
                    );
                    epoch = await store.AdvanceAuthorizationEpochAsync(
                        identity.UserId,
                        ct
                    );
                }
            }
        }

        if (!accepted)
        {
            await PersistDeniedAttemptAsync(
                identity.UserId,
                now,
                transaction,
                ct
            );
            throw InvalidCode();
        }

        session = await store.IssueProofAsync(
            identity.SessionId,
            epoch,
            now,
            identity.ExpiresAt,
            ct
        );
        store.AddAudit(
            new(
                identity.UserId,
                operation switch
                {
                    "Enroll" => "identity.mfa.enroll",
                    "Rotate" => "identity.mfa.rotate",
                    _ => "identity.mfa.verify",
                },
                now,
                Guid.NewGuid(),
                "Succeeded",
                new Dictionary<string, string>
                {
                    ["method"] =
                        operation == "Verify" && input.Method == "recovery"
                            ? "recovery"
                            : "totp",
                }
            )
        );
        await store.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return new(
            AdminMfaPolicy.Describe(true, session, identity, epoch, now),
            recoveryCodes
        );
    }

    public async Task<AdminMfaStatus> RequireWorkspaceAsync(
        bool sensitive,
        CancellationToken ct
    )
    {
        await using var transaction = await store.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.AdminAccess,
            false,
            sensitive,
            ct
        );
        await transaction.CommitAsync(ct);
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
        var identity = await identityContext.ReadSessionAsync(ct);
        if (identity is null)
            return;

        await using var transaction = await store.BeginAsync(ct);
        var session = await store.LoadOwnedSessionAsync(
            identity.SessionId,
            identity.UserId,
            ct
        );
        if (session is not null)
        {
            await store.RevokeSessionAsync(
                identity.SessionId,
                clock.GetUtcNow(),
                ct
            );
            await store.SaveAsync(ct);
        }
        await transaction.CommitAsync(ct);
    }

    private async Task<(
        MfaSessionIdentity Identity,
        long Epoch
    )> RequireCurrentAsync(CancellationToken ct)
    {
        var identity = await identityContext.ReadSessionAsync(ct)
            ?? throw Changed();
        var account = await identityContext.FindAccountAsync(
            identity.UserId,
            ct
        );
        if (
            !AdminMfaPolicy.IsEligible(account, identity, clock.GetUtcNow())
            || !await identityContext.HasAdministratorAccessAsync(
                identity.UserId,
                ct
            )
        )
            throw AccountGovernanceAuthority.Denied();
        return (
            identity,
            await store.ReadAuthorizationEpochAsync(identity.UserId, ct)
        );
    }

    private async Task<bool> ConsumeFactorAsync(
        AdminMfaFactorState factor,
        string? method,
        string? code,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (method == "recovery")
            return await store.ConsumeRecoveryCodeAsync(
                factor.UserId,
                code,
                now,
                ct
            );
        if (method is not (null or "totp"))
            return false;
        var step = secrets.MatchTotp(
            factor.UserId,
            factor.ProtectedSecret,
            code,
            now,
            factor.LastAcceptedStep
        );
        if (step is not { } acceptedStep)
            return false;
        await store.ConsumeTotpStepAsync(factor.UserId, acceptedStep, now, ct);
        return true;
    }

    private async Task PersistDeniedAttemptAsync(
        Guid userId,
        DateTimeOffset now,
        IApplicationTransaction transaction,
        CancellationToken ct
    )
    {
        await store.RecordFailureAsync(userId, now, ct);
        store.AddAudit(
            new(
                userId,
                "identity.mfa.denied",
                now,
                Guid.NewGuid(),
                "Denied",
                new Dictionary<string, string>
                {
                    ["reason"] = "invalid_credential",
                }
            )
        );
        await store.SaveAsync(ct);
        // Failed credentials count even though the caller receives an error.
        await transaction.CommitAsync(ct);
    }

    private static UseCaseException Changed() =>
        new(401, "identity.invalid_session", "Sign in again.");

    private static UseCaseException InvalidCode() =>
        new(403, "identity.mfa_invalid_credential", "Verification failed.");
}
