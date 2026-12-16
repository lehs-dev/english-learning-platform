using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Identity;
using TeacherApplicationAggregate = EStudy.Domain.Identity.TeacherApplication;

namespace EStudy.Core.Tests.Identity;

internal sealed class InMemoryTeacherPartnership
    : ITeacherPartnershipIdentity,
        ITeacherPartnershipAccounts,
        ITeacherActivationGrants,
        ITeacherApplicationDecisions,
        ITeacherPartnershipUnitOfWork,
        ITeacherRoleTemplateReader,
        IGovernanceAuthorityStore,
        IGovernanceProofSource
{
    internal Dictionary<Guid, TeacherCredentialSnapshot> Credentials
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, AccountAccessSnapshot> Accounts
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, string> Passwords { get; private set; } = [];
    internal Dictionary<Guid, int> PasswordFailures { get; private set; } = [];
    internal HashSet<Guid> LockedOut { get; } = [];
    internal Dictionary<Guid, HashSet<string>> PermissionsByUser { get; } = [];
    internal Dictionary<Guid, TeacherAccountLink> Links { get; private set; } =
    [];
    internal Dictionary<Guid, TeacherActivationGrantSnapshot> Grants
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, TeacherDecisionSnapshot> Receipts
    {
        get;
        private set;
    } = [];
    internal Dictionary<Guid, TeacherApplicationAggregate> Applications
    {
        get;
        private set;
    } = [];
    internal HashSet<Guid> ApplicationsWithSuccessors { get; } = [];
    internal Dictionary<Guid, long> Epochs { get; private set; } = [];
    internal List<PendingTeacherAccount> Provisioned { get; private set; } = [];
    internal List<GovernanceMutationAudit> Audits { get; private set; } = [];
    internal List<(
        Guid LearnerId,
        Guid ApplicationId,
        string Kind,
        DateTimeOffset At
    )> Notices { get; private set; } = [];
    internal List<string> Events { get; } = [];
    internal MfaSessionIdentity? Session { get; set; }
    internal InMemoryGovernanceMutations Governance { get; }
    internal TeacherRoleTemplateSnapshot? RoleTemplate { get; set; }
    internal bool FailedPasswordWriteSucceeds { get; set; } = true;
    internal bool AddPasswordSucceeds { get; set; } = true;
    internal int? FailOnSave { get; set; }
    internal int Saves { get; private set; }
    internal int Commits { get; private set; }
    internal int SignIns { get; private set; }
    internal TestApplicationTransaction? LastTransaction { get; private set; }

    internal InMemoryTeacherPartnership(
        Guid administratorId,
        DateTimeOffset now
    )
    {
        Governance = new(administratorId, now);
        Governance.ActorGrants.UnionWith([
            Permissions.TeacherApplicationApprove,
            Permissions.TeacherApplicationReview,
            Permissions.TeacherActivationReissue,
            Permissions.AssignRoles,
        ]);
        RoleTemplate = new(
            Guid.NewGuid(),
            [new("permission", Permissions.Create)],
            TeacherPermissionTemplate.Grants.ToHashSet(StringComparer.Ordinal),
            true,
            false
        );
    }

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin");
        var credentials = new Dictionary<Guid, TeacherCredentialSnapshot>(
            Credentials
        );
        var accounts = new Dictionary<Guid, AccountAccessSnapshot>(Accounts);
        var passwords = new Dictionary<Guid, string>(Passwords);
        var failures = new Dictionary<Guid, int>(PasswordFailures);
        var links = new Dictionary<Guid, TeacherAccountLink>(Links);
        var grants = new Dictionary<Guid, TeacherActivationGrantSnapshot>(
            Grants
        );
        var receipts = new Dictionary<Guid, TeacherDecisionSnapshot>(Receipts);
        var applications = Applications.ToDictionary(
            entry => entry.Key,
            entry => Clone(entry.Value)
        );
        var epochs = new Dictionary<Guid, long>(Epochs);
        var provisioned = Provisioned.ToList();
        var audits = Audits.ToList();
        var notices = Notices.ToList();
        var roles = new Dictionary<Guid, GovernanceRoleSnapshot>(
            Governance.Roles
        );
        var claims = new Dictionary<Guid, GovernanceRoleClaims>(
            Governance.Claims
        );
        var provenance = new Dictionary<(Guid, string), (Guid, DateTimeOffset)>(
            Governance.GrantProvenance
        );
        LastTransaction = new(
            () =>
            {
                Commits++;
                Events.Add("commit");
            },
            () =>
            {
                Credentials = credentials;
                Accounts = accounts;
                Passwords = passwords;
                PasswordFailures = failures;
                Links = links;
                Grants = grants;
                Receipts = receipts;
                Applications = applications;
                Epochs = epochs;
                Provisioned = provisioned;
                Audits = audits;
                Notices = notices;
                Restore(Governance.Roles, roles);
                Restore(Governance.Claims, claims);
                Restore(Governance.GrantProvenance, provenance);
                Events.Add("rollback");
            }
        );
        return Task.FromResult<IApplicationTransaction>(LastTransaction);
    }

    public Task AcquireApplicationAsync(Guid learnerId, CancellationToken ct)
    {
        Events.Add("lock-application");
        return Task.CompletedTask;
    }

    public Task AdvanceAuthorizationAsync(Guid userId, CancellationToken ct)
    {
        Epochs[userId] = Epochs.GetValueOrDefault(userId) + 1;
        Events.Add("advance-epoch");
        return Task.CompletedTask;
    }

    public void AddNotice(
        Guid learnerId,
        Guid applicationId,
        string kind,
        DateTimeOffset now
    ) => Notices.Add((learnerId, applicationId, kind, now));

    public void AddAudit(GovernanceMutationAudit entry) => Audits.Add(entry);

    public Task SaveAsync(CancellationToken ct)
    {
        Saves++;
        Events.Add("save");
        if (FailOnSave == Saves)
            throw TeacherPartnershipErrors.Conflict();
        return Task.CompletedTask;
    }

    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct) =>
        Task.FromResult(Session);

    public Task<TeacherCredentialSnapshot?> ReadCredentialsAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Credentials.GetValueOrDefault(userId));

    public Task<TeacherCredentialSnapshot?> LoadCredentialsAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Credentials.GetValueOrDefault(userId));

    public Task<TeacherCredentialSnapshot?> LoadCredentialsByNameAsync(
        string userName,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Credentials.Values.SingleOrDefault(user =>
                string.Equals(
                    user.UserName,
                    userName,
                    StringComparison.OrdinalIgnoreCase
                )
            )
        );

    public Task<bool> HasPasswordAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(
            Credentials.GetValueOrDefault(userId)?.HasPassword == true
        );

    public Task<bool> IsLockedOutAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(LockedOut.Contains(userId));

    public Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    )
    {
        Events.Add($"verify:{userId}");
        return Task.FromResult(Passwords.GetValueOrDefault(userId) == password);
    }

    public Task<bool> RecordFailedPasswordAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        if (FailedPasswordWriteSucceeds)
            PasswordFailures[userId] =
                PasswordFailures.GetValueOrDefault(userId) + 1;
        Events.Add("password-failure");
        return Task.FromResult(FailedPasswordWriteSucceeds);
    }

    public Task<bool> AddPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    )
    {
        Events.Add("add-password");
        if (AddPasswordSucceeds)
        {
            Passwords[userId] = password;
            Credentials[userId] = Credentials[userId] with
            {
                HasPassword = true,
            };
        }
        return Task.FromResult(AddPasswordSucceeds);
    }

    public Task<bool> PasswordSignInAsync(
        Guid userId,
        string password,
        CancellationToken ct
    )
    {
        SignIns++;
        return Task.FromResult(
            !LockedOut.Contains(userId)
                && Passwords.GetValueOrDefault(userId) == password
        );
    }

    public Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add($"grants:{userId}");
        return Task.FromResult<IReadOnlySet<string>>(
            userId == Governance.AuthorityAccount.UserId
                ? Governance.ActorGrants
                : PermissionsByUser.GetValueOrDefault(userId) ?? []
        );
    }

    public Task<AccountAccessSnapshot?> ReadAccessAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Accounts.GetValueOrDefault(userId));

    public Task<AccountAccessSnapshot?> LoadForUpdateAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Accounts.GetValueOrDefault(userId));

    public Task<TeacherAccountLink?> FindLearnerLinkAsync(
        Guid learnerId,
        CancellationToken ct
    ) => Task.FromResult(Links.GetValueOrDefault(learnerId));

    public Task<TeacherAccountLink?> FindTeacherLinkAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Links.Values.SingleOrDefault(link => link.TeacherId == teacherId)
        );

    public void AddPendingTeacher(PendingTeacherAccount account)
    {
        Provisioned.Add(account);
        Credentials.Add(
            account.Id,
            new(account.Id, account.UserName, false, false, "new-teacher-stamp")
        );
        Accounts.Add(
            account.Id,
            new(
                account.Id,
                "Teacher",
                "PendingActivation",
                false,
                Guid.NewGuid()
            )
        );
        Links.Add(
            account.LearnerId,
            new(account.LearnerId, account.Id, account.CreatedAt)
        );
    }

    public Task<Guid> ActivateAsync(
        Guid teacherId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var revision = Guid.NewGuid();
        Accounts[teacherId] = Accounts[teacherId] with
        {
            ActivationState = "Active",
            Revision = revision,
        };
        Events.Add("activate");
        return Task.FromResult(revision);
    }

    public Task<Guid> RenewActivationAsync(
        Guid teacherId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var revision = Guid.NewGuid();
        Accounts[teacherId] = Accounts[teacherId] with { Revision = revision };
        Events.Add("renew");
        return Task.FromResult(revision);
    }

    public Task<TeacherNoticeView[]> NoticesAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Notices
                .Where(notice => notice.LearnerId == learnerId)
                .Select(notice => new TeacherNoticeView(
                    Guid.NewGuid(),
                    notice.Kind,
                    notice.At
                ))
                .ToArray()
        );

    public Task<TeacherActivationGrantSnapshot?> FindAsync(
        Guid grantId,
        CancellationToken ct
    ) => Task.FromResult(Grants.GetValueOrDefault(grantId));

    public Task<TeacherActivationGrantSnapshot?> FindForLearnerAsync(
        Guid grantId,
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Grants.Values.SingleOrDefault(grant =>
                grant.Id == grantId
                && grant.LearnerId == learnerId
                && grant.TeacherId == teacherId
            )
        );

    public Task<TeacherActivationGrantSnapshot?> CurrentForLearnerAsync(
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Grants.Values.SingleOrDefault(grant =>
                grant.LearnerId == learnerId
                && grant.TeacherId == teacherId
                && grant.ConsumedAt is null
                && grant.RevokedAt is null
            )
        );

    public Task<TeacherActivationGrantSnapshot?> CurrentForTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Grants.Values.SingleOrDefault(grant =>
                grant.TeacherId == teacherId
                && grant.ConsumedAt is null
                && grant.RevokedAt is null
            )
        );

    public Task<bool> RequestConsumedAsync(
        Guid requestId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Grants.Values.Any(grant => grant.ConsumedRequestId == requestId)
        );

    public void Add(TeacherActivationGrantSnapshot grant)
    {
        Grants.Add(grant.Id, grant);
        Events.Add("add-grant");
    }

    public Task ConsumeAsync(
        Guid grantId,
        Guid requestId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        Grants[grantId] = Grants[grantId] with
        {
            ConsumedAt = now,
            ConsumedRequestId = requestId,
        };
        Events.Add("consume");
        return Task.CompletedTask;
    }

    public Task RevokeAsync(
        Guid grantId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        Grants[grantId] = Grants[grantId] with { RevokedAt = now };
        Events.Add("revoke");
        return Task.CompletedTask;
    }

    public Task<Guid?> ApplicantAsync(
        Guid applicationId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Applications.GetValueOrDefault(applicationId)?.ApplicantLearnerId
        );

    public Task<TeacherApplicationAggregate> LoadAsync(
        Guid applicationId,
        CancellationToken ct
    )
    {
        Events.Add("load-application");
        return Task.FromResult(Applications[applicationId]);
    }

    public Task<TeacherDecisionSnapshot?> ReceiptAsync(
        Guid applicationId,
        CancellationToken ct
    ) => Task.FromResult(Receipts.GetValueOrDefault(applicationId));

    public Task<bool> RequestExistsAsync(
        Guid requestId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Receipts.Values.Any(receipt => receipt.RequestId == requestId)
        );

    public Task<bool> HasSuccessorAsync(
        Guid applicationId,
        CancellationToken ct
    ) => Task.FromResult(ApplicationsWithSuccessors.Contains(applicationId));

    public Task<Guid> ApplicationForTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Receipts
                .Values.Single(receipt => receipt.TeacherId == teacherId)
                .ApplicationId
        );

    public void AddReceipt(TeacherDecisionSnapshot receipt) =>
        Receipts.Add(receipt.ApplicationId, receipt);

    Task<TeacherRoleTemplateSnapshot?> ITeacherRoleTemplateReader.FindAsync(
        CancellationToken ct
    ) => Task.FromResult(RoleTemplate);

    public void RequireTransaction()
    {
        if (LastTransaction is null || LastTransaction.Disposed)
            throw new InvalidOperationException("A transaction is required.");
    }

    public Task<GovernanceSessionProof?> ReadCurrentAsync(
        CancellationToken ct
    ) => Governance.ReadCurrentAsync(ct);

    public Task<GovernanceAuthorityAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    ) => Governance.FindAccountAsync(userId, ct);

    public Task<
        IReadOnlyList<GovernanceAuthorityAccount>
    > ReadAdministratorCandidatesAsync(CancellationToken ct) =>
        Governance.ReadAdministratorCandidatesAsync(ct);

    private static void Restore<TKey, TValue>(
        Dictionary<TKey, TValue> target,
        Dictionary<TKey, TValue> snapshot
    )
        where TKey : notnull
    {
        target.Clear();
        foreach (var pair in snapshot)
            target.Add(pair.Key, pair.Value);
    }

    private static TeacherApplicationAggregate Clone(
        TeacherApplicationAggregate source
    )
    {
        if (source.PreviousApplicationId is not null)
            throw new InvalidOperationException(
                "This fixture stores first submissions only."
            );
        var revision =
            source.Status == TeacherApplicationStatus.Pending
                ? source.Rev
                : Guid.NewGuid();
        var result = TeacherApplicationAggregate.Submit(
            source.Id,
            source.ApplicantLearnerId,
            source.Form,
            revision,
            source.SubmittedAt
        );
        if (source.Status == TeacherApplicationStatus.Approved)
            result.Approve(
                source.DecidedBy!.Value,
                revision,
                source.Rev,
                source.DecidedAt!.Value
            );
        if (source.Status == TeacherApplicationStatus.Rejected)
            result.Reject(
                source.DecidedBy!.Value,
                revision,
                source.Rev,
                source.DecisionReason,
                source.DecidedAt!.Value
            );
        return result;
    }
}
