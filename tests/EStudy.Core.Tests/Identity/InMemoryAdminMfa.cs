using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class InMemoryAdminMfa
    : IAdminMfaIdentityContext,
        IAdminMfaStateStore,
        IAdminMfaSecretProvider,
        IGovernanceAuthorityStore,
        IGovernanceProofSource
{
    internal static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );
    internal static readonly Guid UserId = Guid.Parse(
        "1c876c29-f9a0-4c62-a539-d75448528227"
    );
    internal static readonly Guid SessionId = Guid.Parse(
        "76d66952-83d9-4c7e-a5fe-b91671f714e2"
    );
    internal const string RecoveryCode = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    internal MfaSessionIdentity? Identity = new(
        UserId,
        SessionId,
        "stamp",
        Now.AddHours(12)
    );
    internal AdminMfaAccount? Account = new(
        true,
        true,
        "stamp",
        false,
        null,
        "Admin",
        "Active",
        Now.AddDays(-1),
        false
    );
    internal AdminMfaSessionState? Session;
    internal AdminMfaFactorState? Factor;
    internal GovernanceSessionProof Proof = new(
        UserId,
        SessionId,
        "stamp",
        7,
        Now.AddHours(-1),
        Now.AddHours(1),
        Now
    );
    internal HashSet<string> Grants = new(
        [Permissions.AdminAccess],
        StringComparer.Ordinal
    );
    internal List<DateTimeOffset> Failures = [];
    internal HashSet<string> RecoveryCodes = [RecoveryCode];
    internal List<AdminMfaAuditEntry> Audits = [];
    internal List<string> Events = [];
    internal List<long> PreviouslyAcceptedSteps = [];
    internal TestClock Clock = new(Now);
    internal TestAdminMfaEnrollmentSecret? LastSecret;
    internal long Epoch = 7;
    internal bool PasswordAccepted = true;
    internal bool FailSave;
    internal bool FailCommit;
    internal bool TransactionActive;
    internal int Begun;
    internal int Commits;
    internal int Saves;
    internal int PasswordChecks;
    internal int RecoveryConsumptions;
    internal int Replacements;

    internal AdminMfaService Service() =>
        new(this, this, this, new(this, this, Clock), Clock);

    internal void SetChallenge(
        string operation = "Verify",
        bool enrolled = true
    )
    {
        if (enrolled && Factor is null)
            Factor = new(UserId, "old-factor", 99);
        Session = new(
            SessionId,
            UserId,
            "stamp",
            Epoch,
            null,
            Guid.NewGuid(),
            operation,
            Now.AddMinutes(5),
            operation == "Verify" ? null : "new-factor",
            operation == "Verify" ? null : Now,
            null,
            null,
            null
        );
    }

    internal AdminMfaVerifyInput Verification(
        string code = "old-code",
        string? method = "totp",
        string? oldCode = null,
        string? oldMethod = null
    ) =>
        new(
            Session?.ChallengeId
                ?? throw new InvalidOperationException(
                    "A challenge is required."
                ),
            code,
            method,
            oldCode,
            oldMethod,
            UserId
        );

    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct) =>
        Task.FromResult(Identity);

    public Task<AdminMfaAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Account);

    public Task<bool> HasAdministratorAccessAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Grants.Contains(Permissions.AdminAccess));

    public Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    )
    {
        Events.Add("password");
        PasswordChecks++;
        return Task.FromResult(PasswordAccepted);
    }

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin");
        Begun++;
        TransactionActive = true;
        var session = Session;
        var factor = Factor;
        var epoch = Epoch;
        var failures = Failures.ToList();
        var recovery = RecoveryCodes.ToHashSet();
        var audits = Audits.ToList();
        return Task.FromResult<IApplicationTransaction>(
            new AdminMfaTestTransaction(
                () =>
                {
                    Events.Add("commit");
                    if (FailCommit)
                        throw new IOException("Commit failed.");
                    Commits++;
                },
                () =>
                {
                    Events.Add("rollback");
                    Session = session;
                    Factor = factor;
                    Epoch = epoch;
                    Failures = failures;
                    RecoveryCodes = recovery;
                    Audits = audits;
                },
                () =>
                {
                    Events.Add("dispose-transaction");
                    TransactionActive = false;
                }
            )
        );
    }

    public Task SaveAsync(CancellationToken ct)
    {
        Events.Add("save");
        Saves++;
        if (FailSave)
            throw new IOException("Save failed.");
        return Task.CompletedTask;
    }

    public Task<long> ReadAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Epoch);

    public Task<long> AdvanceAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("advance-epoch");
        return Task.FromResult(++Epoch);
    }

    public Task<bool> HasFactorAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(Factor is not null);

    public Task<AdminMfaFactorState?> FindFactorAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Factor);

    public Task<AdminMfaSessionState?> ReadSessionAsync(
        Guid sessionId,
        CancellationToken ct
    ) => Task.FromResult(Session);

    public Task<AdminMfaSessionState?> LoadSessionAsync(
        Guid sessionId,
        CancellationToken ct
    ) => Task.FromResult(Session);

    public Task<AdminMfaSessionState?> LoadOwnedSessionAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Session?.UserId == userId ? Session : null);

    public Task<IReadOnlyList<DateTimeOffset>> GetOrCreateFailureHistoryAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("failure-history");
        return Task.FromResult<IReadOnlyList<DateTimeOffset>>(Failures);
    }

    public Task RecordFailureAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        Events.Add("failure");
        Failures = Failures.Where(at => at > now.AddMinutes(-5)).ToList();
        if (Failures.Count < 5)
            Failures.Add(now);
        return Task.CompletedTask;
    }

    public void AddSession(MfaSessionIdentity identity, long epoch) =>
        Session = new(
            identity.SessionId,
            identity.UserId,
            identity.Stamp,
            epoch,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null
        );

    public Task RebindSessionAsync(
        Guid sessionId,
        string stamp,
        long epoch,
        CancellationToken ct
    )
    {
        Events.Add("rebind");
        Session = RequireSession() with
        {
            SecurityStamp = stamp,
            AuthorizationEpoch = epoch,
            ChallengeId = null,
            ChallengeKind = null,
            ChallengeExpiresAt = null,
            PendingProtectedSecret = null,
            PasswordVerifiedAt = null,
            ProofIssuedAt = null,
            ProofExpiresAt = null,
            StepUpAt = null,
        };
        return Task.CompletedTask;
    }

    public Task<AdminMfaSessionState> StartChallengeAsync(
        Guid sessionId,
        Guid challengeId,
        string operation,
        DateTimeOffset now,
        string? protectedSecret,
        bool passwordVerified,
        CancellationToken ct
    )
    {
        Events.Add("challenge");
        Session = RequireSession() with
        {
            ChallengeId = challengeId,
            ChallengeKind = operation,
            ChallengeExpiresAt = now.AddMinutes(5),
            PendingProtectedSecret = protectedSecret,
            PasswordVerifiedAt = passwordVerified ? now : null,
        };
        return Task.FromResult(Session);
    }

    public Task<AdminMfaSessionState> IssueProofAsync(
        Guid sessionId,
        long epoch,
        DateTimeOffset now,
        DateTimeOffset sessionExpiry,
        CancellationToken ct
    )
    {
        Events.Add("proof");
        Session = RequireSession() with
        {
            AuthorizationEpoch = epoch,
            ProofIssuedAt = now,
            ProofExpiresAt =
                now.AddHours(8) < sessionExpiry
                    ? now.AddHours(8)
                    : sessionExpiry,
            StepUpAt = now,
            ChallengeId = null,
            ChallengeKind = null,
            ChallengeExpiresAt = null,
            PendingProtectedSecret = null,
            PasswordVerifiedAt = null,
        };
        return Task.FromResult(Session);
    }

    public Task RevokeSessionAsync(
        Guid sessionId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        Session = RequireSession() with
        {
            RevokedAt = now,
            ChallengeId = null,
            ChallengeKind = null,
            ChallengeExpiresAt = null,
            PendingProtectedSecret = null,
            PasswordVerifiedAt = null,
            ProofIssuedAt = null,
            ProofExpiresAt = null,
            StepUpAt = null,
        };
        return Task.CompletedTask;
    }

    public void AddFactor(Guid userId) => Factor = new(userId, "", -1);

    public Task<string[]> ReplaceFactorAsync(
        Guid userId,
        string protectedSecret,
        long acceptedStep,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (Factor is null)
            throw new InvalidOperationException("A factor is required.");
        Events.Add("replace-factor");
        Replacements++;
        Factor = new(userId, protectedSecret, acceptedStep);
        var codes = Enumerable
            .Range(1, 10)
            .Select(number => number.ToString("D32"))
            .ToArray();
        RecoveryCodes = codes.ToHashSet();
        return Task.FromResult(codes);
    }

    public Task ConsumeTotpStepAsync(
        Guid userId,
        long step,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        Events.Add("consume-step");
        var factor = Factor
            ?? throw new InvalidOperationException("A factor is required.");
        if (step <= factor.LastAcceptedStep)
            throw new InvalidOperationException("TOTP step already consumed.");
        Factor = factor with { LastAcceptedStep = step };
        return Task.CompletedTask;
    }

    public Task<bool> ConsumeRecoveryCodeAsync(
        Guid userId,
        string? code,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        Events.Add("consume-recovery");
        RecoveryConsumptions++;
        return Task.FromResult(code is not null && RecoveryCodes.Remove(code));
    }

    public void AddAudit(AdminMfaAuditEntry entry)
    {
        Events.Add($"audit:{entry.Outcome}");
        Audits.Add(entry);
    }

    public IAdminMfaEnrollmentSecret CreateEnrollment(Guid userId)
    {
        Events.Add("create-secret");
        return LastSecret = new(Events);
    }

    public long? MatchTotp(
        Guid userId,
        string protectedSecret,
        string? code,
        DateTimeOffset now,
        long previouslyAcceptedStep
    )
    {
        Events.Add($"match:{protectedSecret}");
        PreviouslyAcceptedSteps.Add(previouslyAcceptedStep);
        long? step = (protectedSecret, code) switch
        {
            ("old-factor", "old-code") => 100,
            ("new-factor", "new-code") => 200,
            _ => null,
        };
        return step > previouslyAcceptedStep ? step : null;
    }

    public void RequireTransaction()
    {
        Events.Add("require-authority-transaction");
        if (!TransactionActive)
            throw new InvalidOperationException(
                "Security transaction required."
            );
    }

    public Task<GovernanceSessionProof?> ReadCurrentAsync(
        CancellationToken ct
    ) => Task.FromResult<GovernanceSessionProof?>(Proof);

    Task<GovernanceAuthorityAccount?> IGovernanceAuthorityStore.FindAccountAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Account is { } account
                ? new GovernanceAuthorityAccount(
                    userId,
                    account.HasPassword,
                    account.SecurityStamp,
                    account.EmailConfirmed,
                    account.AccountKind,
                    account.ActivationState,
                    account.ActivatedAt,
                    account.IsSuspended,
                    account.LockoutEnabled,
                    account.LockoutEnd,
                    Epoch,
                    new HashSet<UserManagementScope>()
                )
                : null
        );

    public Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult<IReadOnlySet<string>>(Grants);

    public Task<
        IReadOnlyList<GovernanceAuthorityAccount>
    > ReadAdministratorCandidatesAsync(CancellationToken ct) =>
        throw new InvalidOperationException(
            "MFA does not enumerate administrator candidates."
        );

    private AdminMfaSessionState RequireSession() =>
        Session
        ?? throw new InvalidOperationException("A session is required.");
}
