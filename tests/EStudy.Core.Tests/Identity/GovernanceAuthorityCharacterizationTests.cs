using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Identity;

internal static class GovernanceAuthorityCharacterizationTests
{
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );
    private static readonly Guid UserId = Guid.Parse(
        "93f3bb65-95e9-46e0-9e56-c5b8a35f2e65"
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Governance authority characterization",
            (
                "Authority rejects expired proof before reading account state",
                ExpiredProof
            ),
            (
                "Authority rejects changed epoch and changed security stamp",
                ChangedIdentity
            ),
            (
                "Authority uses exact permissions and current account eligibility",
                ExactGrant
            ),
            (
                "Privileged verification expires exactly after five minutes",
                StepUpWindow
            ),
            (
                "Last administrator protection ignores temporary lockout",
                LastAdministrator
            )
        );

    private static async Task ExpiredProof()
    {
        var store = new AuthorityFacts();
        store.Proof = store.Proof with { ExpiresAt = Now };
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            Create(store)
                .RequireAsync(Permissions.ReadAudit, false, false, default)
        );
        Equal(1, store.TransactionChecks);
        Equal(0, store.AccountReads);
    }

    private static async Task ChangedIdentity()
    {
        var store = new AuthorityFacts();
        store.Account = store.Account with { AuthorizationEpoch = 3 };
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            Create(store)
                .RequireAsync(Permissions.ReadAudit, false, false, default)
        );
        store.Account = store.Account with
        {
            AuthorizationEpoch = 2,
            SecurityStamp = "new-stamp",
        };
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            Create(store)
                .RequireAsync(Permissions.ReadAudit, false, false, default)
        );
    }

    private static async Task ExactGrant()
    {
        var store = new AuthorityFacts();
        store.Grants.Remove(Permissions.ReadAudit);
        store.Grants.Add(Permissions.ReadAudit.ToUpperInvariant());
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            Create(store)
                .RequireAsync(Permissions.ReadAudit, false, false, default)
        );
        store.Grants.Add(Permissions.ReadAudit);
        store.Account = store.Account with { AccountKind = "Teacher" };
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            Create(store)
                .RequireAsync(Permissions.ReadAudit, false, false, default)
        );
    }

    private static async Task StepUpWindow()
    {
        var store = new AuthorityFacts();
        store.Proof = store.Proof with { StepUpAt = Now.AddMinutes(-5) };
        await UseCaseErrorAsync(403, "identity.step_up_required", () =>
            Create(store)
                .RequireAsync(Permissions.ReadAudit, false, true, default)
        );
        store.Proof = store.Proof with
        {
            StepUpAt = Now.AddMinutes(-5).AddTicks(1),
        };
        var actor = await Create(store)
            .RequireAsync(Permissions.ReadAudit, true, true, default);
        Equal(UserId, actor.UserId);
        Equal(true, actor.StructuralSuperAdmin);
    }

    private static async Task LastAdministrator()
    {
        var store = new AuthorityFacts();
        store.Account = store.Account with
        {
            LockoutEnabled = true,
            LockoutEnd = Now.AddHours(1),
        };
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            Create(store)
                .RequireAsync(Permissions.ReadAudit, false, false, default)
        );
        await Create(store).RequireLastEligibleAsync(default);
        store.Grants.Remove(Permissions.ManageRoles);
        await UseCaseErrorAsync(409, "identity.last_super_admin", () =>
            Create(store).RequireLastEligibleAsync(default)
        );
    }

    private static AccountGovernanceAuthority Create(AuthorityFacts facts) =>
        new(facts, facts, new TestClock(Now));

    private sealed class AuthorityFacts
        : IGovernanceAuthorityStore,
            IGovernanceProofSource
    {
        internal GovernanceSessionProof Proof = new(
            UserId,
            Guid.NewGuid(),
            "stamp",
            2,
            Now.AddHours(-1),
            Now.AddHours(1),
            Now
        );
        internal GovernanceAuthorityAccount Account = new(
            UserId,
            true,
            "stamp",
            true,
            "Admin",
            "Active",
            Now.AddDays(-1),
            false,
            false,
            null,
            2,
            new HashSet<UserManagementScope>()
        );
        internal HashSet<string> Grants = new(
            AccountAuthorizationPolicy.ProtectedCapabilities,
            StringComparer.Ordinal
        );
        internal int TransactionChecks;
        internal int AccountReads;

        public void RequireTransaction() => TransactionChecks++;

        public Task<GovernanceSessionProof?> ReadCurrentAsync(
            CancellationToken ct
        ) => Task.FromResult<GovernanceSessionProof?>(Proof);

        public Task<GovernanceAuthorityAccount?> FindAccountAsync(
            Guid userId,
            CancellationToken ct
        )
        {
            AccountReads++;
            return Task.FromResult<GovernanceAuthorityAccount?>(Account);
        }

        public Task<IReadOnlySet<string>> ReadGrantsAsync(
            Guid userId,
            CancellationToken ct
        ) => Task.FromResult<IReadOnlySet<string>>(Grants);

        public Task<
            IReadOnlyList<GovernanceAuthorityAccount>
        > ReadAdministratorCandidatesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<GovernanceAuthorityAccount>>([
                Account,
            ]);
    }
}
