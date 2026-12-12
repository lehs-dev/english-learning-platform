using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Application.Identity.Accounts;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class InMemoryGovernanceMutations
    : IGovernanceRoleStore,
        IGovernanceAccountStore,
        IGovernanceMutationUnitOfWork,
        IGovernanceAuthorityStore,
        IGovernanceProofSource
{
    internal Dictionary<Guid, GovernanceRoleSnapshot> Roles
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, GovernanceRoleClaims> Claims
    {
        get;
        private set;
    } = [];
    internal HashSet<(Guid RoleId, Guid UserId)> Memberships
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, AccountAccessSnapshot> Accounts
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, HashSet<string>> Grants { get; } = [];
    internal Dictionary<Guid, long> Epochs { get; private set; } = [];
    internal Dictionary<
        (Guid RoleId, string Permission),
        (Guid ActorId, DateTimeOffset At)
    > GrantProvenance { get; private set; } = [];
    internal Dictionary<Guid, string> SecurityStamps { get; private set; } = [];
    internal List<GovernanceMutationAudit> Audits { get; private set; } = [];
    internal List<Guid> SuspensionEvents { get; private set; } = [];
    internal List<string> Events { get; } = [];
    internal HashSet<string> ActorGrants { get; } =
        new(
            AccountAuthorizationPolicy.ProtectedCapabilities,
            StringComparer.Ordinal
        );
    internal GovernanceAuthorityAccount AuthorityAccount { get; set; }
    internal GovernanceSessionProof Proof { get; set; }
    internal bool NoEligibleAdministrator { get; set; }
    internal TestApplicationTransaction? LastTransaction { get; private set; }
    internal int Commits { get; private set; }
    internal int Saves { get; private set; }

    internal InMemoryGovernanceMutations(Guid actorId, DateTimeOffset now)
    {
        Proof = new(
            actorId,
            Guid.NewGuid(),
            "actor-stamp",
            4,
            now.AddHours(-1),
            now.AddHours(1),
            now
        );
        AuthorityAccount = new(
            actorId,
            true,
            "actor-stamp",
            true,
            "Admin",
            "Active",
            now.AddDays(-1),
            false,
            true,
            null,
            4,
            new HashSet<UserManagementScope>
            {
                UserManagementScope.AllLearners,
                UserManagementScope.AllTeachers,
            }
        );
        ActorGrants.UnionWith([
            Permissions.Create,
            Permissions.Review,
            Permissions.ReadReports,
        ]);
    }

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin");
        var roles = new Dictionary<Guid, GovernanceRoleSnapshot>(Roles);
        var claims = new Dictionary<Guid, GovernanceRoleClaims>(Claims);
        var memberships = Memberships.ToHashSet();
        var accounts = new Dictionary<Guid, AccountAccessSnapshot>(Accounts);
        var epochs = new Dictionary<Guid, long>(Epochs);
        var provenance = new Dictionary<(Guid, string), (Guid, DateTimeOffset)>(
            GrantProvenance
        );
        var stamps = new Dictionary<Guid, string>(SecurityStamps);
        var audits = Audits.ToList();
        var suspensionEvents = SuspensionEvents.ToList();
        LastTransaction = new(
            () =>
            {
                Commits++;
                Events.Add("commit");
            },
            () =>
            {
                Roles = roles;
                Claims = claims;
                Memberships = memberships;
                Accounts = accounts;
                Epochs = epochs;
                GrantProvenance = provenance;
                SecurityStamps = stamps;
                Audits = audits;
                SuspensionEvents = suspensionEvents;
                Events.Add("rollback");
            }
        );
        return Task.FromResult<IApplicationTransaction>(LastTransaction);
    }

    public void RequireTransaction()
    {
        if (LastTransaction is null || LastTransaction.Disposed)
            throw new InvalidOperationException("A transaction is required.");
    }

    public Task RequireHeldAsync(CancellationToken ct)
    {
        RequireTransaction();
        Events.Add("require-held");
        return Task.CompletedTask;
    }

    public Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct)
    {
        Events.Add("study-day");
        return Task.CompletedTask;
    }

    public Task<long> ReadAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("epoch");
        return Task.FromResult(Epochs.GetValueOrDefault(userId));
    }

    public Task AdvanceAuthorizationAsync(
        IReadOnlyList<Guid> userIds,
        CancellationToken ct
    )
    {
        Events.Add("advance");
        foreach (var id in userIds.Distinct())
            Epochs[id] = checked(Epochs.GetValueOrDefault(id) + 1);
        return Task.CompletedTask;
    }

    public void AddAudit(GovernanceMutationAudit entry)
    {
        Audits.Add(entry);
        Events.Add("audit");
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        Saves++;
        Events.Add("save");
        return Task.CompletedTask;
    }

    public string? NormalizeName(string name) => name.ToUpperInvariant();

    Task<GovernanceRoleSnapshot?> IGovernanceRoleStore.FindAsync(
        Guid roleId,
        CancellationToken ct
    ) => Task.FromResult(Roles.GetValueOrDefault(roleId));

    public Task<bool> NameExistsAsync(
        string normalizedName,
        Guid? exceptRoleId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Roles.Values.Any(role =>
                role.NormalizedName == normalizedName && role.Id != exceptRoleId
            )
        );

    public Task<GovernanceRoleClaims> ReadClaimsAsync(
        Guid roleId,
        CancellationToken ct
    ) => Task.FromResult(Claims.GetValueOrDefault(roleId) ?? new([], []));

    public Task<IReadOnlyList<Guid>> MembersAsync(
        Guid roleId,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlyList<Guid>>(
            Memberships
                .Where(member => member.RoleId == roleId)
                .Select(member => member.UserId)
                .ToArray()
        );

    public Task<bool> HasAnyMembersAsync(Guid roleId, CancellationToken ct) =>
        Task.FromResult(Memberships.Any(member => member.RoleId == roleId));

    public Task<bool> HasMemberAsync(
        Guid roleId,
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("membership");
        return Task.FromResult(Memberships.Contains((roleId, userId)));
    }

    public void Add(GovernanceRoleSnapshot role)
    {
        Roles.Add(role.Id, role);
        Claims.Add(role.Id, new([], []));
    }

    public Task UpdateAsync(GovernanceRoleSnapshot role, CancellationToken ct)
    {
        Roles[role.Id] = role;
        return Task.CompletedTask;
    }

    public Task ArchiveAsync(
        Guid roleId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        Roles[roleId] = Roles[roleId] with { IsArchived = true };
        return Task.CompletedTask;
    }

    public Task RemoveClaimsAsync(
        Guid roleId,
        IReadOnlySet<string> retainedGovernedPermissions,
        CancellationToken ct
    )
    {
        var previous = Claims[roleId];
        foreach (
            var removed in previous.Governed.Where(code =>
                !retainedGovernedPermissions.Contains(code)
            )
        )
            GrantProvenance.Remove((roleId, removed));
        Claims[roleId] = new(
            [],
            previous
                .Governed.Where(retainedGovernedPermissions.Contains)
                .ToArray()
        );
        return Task.CompletedTask;
    }

    public void AddRuntimeClaim(Guid roleId, string permission) =>
        Claims[roleId] = Claims[roleId] with
        {
            Legacy = Claims[roleId]
                .Legacy.Append(new("permission", permission))
                .ToArray(),
        };

    public void AddGovernedGrant(
        Guid roleId,
        string permission,
        Guid actorId,
        DateTimeOffset now
    )
    {
        Claims[roleId] = Claims[roleId] with
        {
            Governed = Claims[roleId].Governed.Append(permission).ToArray(),
        };
        GrantProvenance.Add((roleId, permission), (actorId, now));
    }

    public Task SetMembershipAsync(
        Guid roleId,
        Guid userId,
        bool assign,
        CancellationToken ct
    )
    {
        if (assign)
            Memberships.Add((roleId, userId));
        else
            Memberships.Remove((roleId, userId));
        return Task.CompletedTask;
    }

    public Task<string?> ReadKindAsync(Guid userId, CancellationToken ct)
    {
        Events.Add("kind");
        return Task.FromResult(Accounts.GetValueOrDefault(userId)?.AccountKind);
    }

    Task<AccountAccessSnapshot?> IGovernanceAccountStore.FindAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("account");
        return Task.FromResult(Accounts.GetValueOrDefault(userId));
    }

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(Accounts.ContainsKey(userId));

    public Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlySet<string>>(
            userId == AuthorityAccount.UserId
                ? ActorGrants
                : Grants.GetValueOrDefault(userId) ?? []
        );

    public Task<Guid> StageSuspensionAsync(
        Guid actorId,
        Guid userId,
        Guid expectedRevision,
        bool suspend,
        string reason,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var revision = Guid.NewGuid();
        Accounts[userId] = Accounts[userId] with
        {
            IsSuspended = suspend,
            Revision = revision,
        };
        SecurityStamps[userId] = Guid.NewGuid().ToString("N");
        return Task.FromResult(revision);
    }

    public Guid AddSuspensionEvent(
        Guid actorId,
        Guid userId,
        bool suspend,
        string reason,
        Guid previousRevision,
        Guid revision,
        DateTimeOffset now
    )
    {
        var id = Guid.NewGuid();
        SuspensionEvents.Add(id);
        return id;
    }

    public Task<GovernanceSessionProof?> ReadCurrentAsync(
        CancellationToken ct
    ) => Task.FromResult<GovernanceSessionProof?>(Proof);

    public Task<GovernanceAuthorityAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Task.FromResult<GovernanceAuthorityAccount?>(
            userId == AuthorityAccount.UserId ? AuthorityAccount : null
        );

    public Task<
        IReadOnlyList<GovernanceAuthorityAccount>
    > ReadAdministratorCandidatesAsync(CancellationToken ct)
    {
        Events.Add("last-admin");
        return Task.FromResult<IReadOnlyList<GovernanceAuthorityAccount>>(
            NoEligibleAdministrator ? [] : [AuthorityAccount]
        );
    }
}
