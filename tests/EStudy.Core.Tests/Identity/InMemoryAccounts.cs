using EStudy.Application.Common;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Authentication;
using EStudy.Application.Identity.Accounts.Profiles;
using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Application.Identity.Accounts.Registration;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class InMemoryAccounts
    : IAccountCreationStore,
        IAccountProvisioningQueries,
        IAccountSignInStore,
        IAccountProfileStore,
        IAccountLockoutStore,
        IAccountUnitOfWork,
        ITrialAccountProvider
{
    internal Dictionary<Guid, AccountIdentityCreation> Identities
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, AccountAccessSnapshot> States
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, AccountProfileResponse> Profiles
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, AccountLockoutSnapshot> Lockouts
    {
        get;
        private set;
    } = [];
    internal Dictionary<string, AccountRoleSnapshot> Roles { get; } =
        new(StringComparer.Ordinal);
    internal Dictionary<
        Guid,
        TeacherLearnerLinkSnapshot
    > LinkCandidates { get; } = [];
    internal List<(Guid LearnerId, Guid TeacherId)> TeacherLinks
    {
        get;
        private set;
    } = [];
    internal List<(Guid AccountId, string Role)> AssignedRoles
    {
        get;
        private set;
    } = [];
    internal HashSet<Guid> LearnerProfiles { get; private set; } = [];
    internal List<AccountAuditEntry> Audits { get; private set; } = [];
    internal List<Guid> AuthorizationChanges { get; private set; } = [];
    internal List<string> Events { get; } = [];
    internal AccountIdentityCreationResult CreationResult { get; set; } =
        AccountIdentityCreationResult.Created;
    internal Exception? SaveFailure { get; set; }
    internal bool SignInSucceeds { get; set; } = true;
    internal bool ResetAttemptsSucceeds { get; set; } = true;
    internal bool ClearLockoutSucceeds { get; set; } = true;
    internal Action? OnBegin { get; set; }
    internal TrialAccountCredentials? Trial { get; set; }
    internal TestApplicationTransaction? LastTransaction { get; private set; }
    internal int Commits { get; private set; }
    internal int IdentityWrites { get; private set; }
    internal int PasswordSignIns { get; private set; }
    internal int TrackerResets { get; private set; }
    internal bool ResetAfterDisposal { get; private set; }
    internal bool? LastPersistentSignIn { get; private set; }

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin");
        OnBegin?.Invoke();
        var identities = new Dictionary<Guid, AccountIdentityCreation>(
            Identities
        );
        var states = new Dictionary<Guid, AccountAccessSnapshot>(States);
        var profiles = new Dictionary<Guid, AccountProfileResponse>(Profiles);
        var lockouts = new Dictionary<Guid, AccountLockoutSnapshot>(Lockouts);
        var links = TeacherLinks.ToList();
        var roles = AssignedRoles.ToList();
        var learners = LearnerProfiles.ToHashSet();
        var audits = Audits.ToList();
        var authorization = AuthorizationChanges.ToList();
        LastTransaction = new(
            () =>
            {
                Commits++;
                Events.Add("commit");
            },
            () =>
            {
                Identities = identities;
                States = states;
                Profiles = profiles;
                Lockouts = lockouts;
                TeacherLinks = links;
                AssignedRoles = roles;
                LearnerProfiles = learners;
                Audits = audits;
                AuthorizationChanges = authorization;
                Events.Add("rollback");
            }
        );
        return Task.FromResult<IApplicationTransaction>(LastTransaction);
    }

    public Task<AccountIdentityCreationResult> CreateIdentityAsync(
        AccountIdentityCreation account,
        string password,
        CancellationToken ct
    )
    {
        Events.Add("create-identity");
        IdentityWrites++;
        if (CreationResult == AccountIdentityCreationResult.Created)
            Identities.Add(account.Id, account);
        return Task.FromResult(CreationResult);
    }

    public Task<bool> AssignRoleAsync(
        Guid accountId,
        string roleName,
        CancellationToken ct
    )
    {
        AssignedRoles.Add((accountId, roleName));
        return Task.FromResult(true);
    }

    public void AddState(
        Guid accountId,
        string displayName,
        string accountKind,
        DateTimeOffset now,
        string? handle = null
    )
    {
        States.Add(
            accountId,
            new(accountId, accountKind, "Active", false, Guid.NewGuid())
        );
        Profiles.Add(
            accountId,
            new(
                accountId,
                Identities[accountId].Email,
                displayName,
                accountKind,
                "Active",
                false,
                now
            )
        );
    }

    public void AddLearnerProfile(Guid accountId, string displayName) =>
        LearnerProfiles.Add(accountId);

    public void AddTeacherLink(
        Guid learnerId,
        Guid teacherId,
        DateTimeOffset now
    ) => TeacherLinks.Add((learnerId, teacherId));

    public Task<AccountRoleSnapshot?> FindRoleAsync(
        string roleName,
        CancellationToken ct
    )
    {
        Events.Add("read-role");
        return Task.FromResult(Roles.GetValueOrDefault(roleName));
    }

    public Task<TeacherLearnerLinkSnapshot> ReadTeacherLearnerLinkAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            LinkCandidates.GetValueOrDefault(learnerId) ?? new(null, false, [])
        );

    public Task<Guid?> FindByEmailAsync(string email, CancellationToken ct)
    {
        Events.Add("find-email");
        return Task.FromResult(
            Identities
                .Values.FirstOrDefault(account => account.Email == email)
                ?.Id
        );
    }

    public Task<Guid?> FindByNameAsync(string userName, CancellationToken ct)
    {
        Events.Add("find-name");
        return Task.FromResult(
            Identities
                .Values.FirstOrDefault(account => account.UserName == userName)
                ?.Id
        );
    }

    public Task<Guid?> FindByIdAsync(Guid accountId, CancellationToken ct)
    {
        Events.Add("find-id");
        return Task.FromResult<Guid?>(
            Identities.ContainsKey(accountId) ? accountId : null
        );
    }

    public Task<AccountAccessSnapshot?> ReadAccessAsync(
        Guid accountId,
        CancellationToken ct
    )
    {
        Events.Add("read-access");
        return Task.FromResult(States.GetValueOrDefault(accountId));
    }

    public Task<bool> PasswordSignInAsync(
        Guid accountId,
        string password,
        bool persistent,
        CancellationToken ct
    )
    {
        Events.Add("password-sign-in");
        PasswordSignIns++;
        LastPersistentSignIn = persistent;
        return Task.FromResult(SignInSucceeds);
    }

    public TrialAccountCredentials? Find() => Trial;

    public Task<AccountProfileResponse?> FindAsync(
        Guid accountId,
        CancellationToken ct
    ) => Task.FromResult(Profiles.GetValueOrDefault(accountId));

    public Task<bool> RenameAsync(
        Guid accountId,
        string displayName,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (!Profiles.TryGetValue(accountId, out var profile))
            return Task.FromResult(false);
        Profiles[accountId] = profile with { Name = displayName };
        States[accountId] = States[accountId] with
        {
            Revision = Guid.NewGuid(),
        };
        return Task.FromResult(true);
    }

    public Task<AccountAccessSnapshot?> FindStateAsync(
        Guid accountId,
        CancellationToken ct
    ) => Task.FromResult(States.GetValueOrDefault(accountId));

    public Task<AccountLockoutSnapshot?> FindLockoutAsync(
        Guid accountId,
        CancellationToken ct
    ) => Task.FromResult(Lockouts.GetValueOrDefault(accountId));

    public Task<bool> ResetFailedAttemptsAsync(
        Guid accountId,
        CancellationToken ct
    )
    {
        Events.Add("reset-attempts");
        if (ResetAttemptsSucceeds)
            Lockouts[accountId] = Lockouts[accountId] with
            {
                FailedAttempts = 0,
            };
        return Task.FromResult(ResetAttemptsSucceeds);
    }

    public Task<bool> ClearLockoutAsync(Guid accountId, CancellationToken ct)
    {
        Events.Add("clear-lockout");
        if (ClearLockoutSucceeds)
            Lockouts[accountId] = Lockouts[accountId] with
            {
                LockoutEnd = null,
            };
        return Task.FromResult(ClearLockoutSucceeds);
    }

    public Task<Guid> RecordChangeAsync(
        Guid accountId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var revision = Guid.NewGuid();
        States[accountId] = States[accountId] with { Revision = revision };
        return Task.FromResult(revision);
    }

    public Task AdvanceAuthorizationAsync(Guid accountId, CancellationToken ct)
    {
        AuthorizationChanges.Add(accountId);
        return Task.CompletedTask;
    }

    public void AddAudit(AccountAuditEntry entry) => Audits.Add(entry);

    public Task SaveChangesAsync(CancellationToken ct)
    {
        if (SaveFailure is not null)
            throw SaveFailure;
        return Task.CompletedTask;
    }

    public void ResetAfterFailedWrite()
    {
        TrackerResets++;
        ResetAfterDisposal = LastTransaction?.Disposed == true;
        Events.Add("reset-tracker");
    }
}
