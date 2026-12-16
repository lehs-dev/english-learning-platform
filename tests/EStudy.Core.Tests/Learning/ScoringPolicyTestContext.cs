using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Learning;

internal sealed class ScoringPolicyTestContext
    : IScoringPolicyStore,
        IAuthorizationContext,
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
    internal readonly Guid ActorId = Guid.Parse(
        "51819196-30c1-45f1-9b05-28f28555e822"
    );
    internal readonly List<string> Events = [];
    internal readonly List<ScoringPolicyVersion> Policies = [];
    internal readonly List<ScoringPolicyAudit> Audits = [];
    internal readonly Dictionary<Guid, ScoringPolicyStatus> Persisted = [];
    internal readonly ScoringPolicyVersion Active;
    internal readonly ScoringPolicyVersion Pending;
    internal TestApplicationTransaction? Transaction;
    internal int Saves;
    internal int? FailSaveNumber;
    public bool IsDevelopment => true;

    internal ScoringPolicyTestContext()
    {
        Active = ScoringPolicyVersion.Create(ActorId, 2, 80, Now.AddDays(-3));
        Active.Approve(ActorId, Now.AddDays(-2));
        Active.Activate(Now.AddDays(-1));
        Pending = ScoringPolicyVersion.Create(ActorId, 3, 75, Now.AddHours(-2));
        Pending.Approve(ActorId, Now.AddHours(-1));
        Policies.AddRange([Active, Pending]);
        foreach (var policy in Policies)
            Persisted.Add(policy.Id, policy.Status);
    }

    internal ScoringPolicyService Service =>
        new(
            this,
            this,
            new(this, this, new TestClock(Now)),
            new TestClock(Now)
        );
    internal ScoringPolicyCommand Activation =>
        new(
            ActorId,
            Pending.Revision,
            null,
            "Activate tested policy",
            Active.Id,
            Active.Revision
        );

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin");
        var snapshot = Persisted.ToDictionary(
            pair => pair.Key,
            pair => pair.Value
        );
        var auditCount = Audits.Count;
        Transaction = new(
            () => Events.Add("commit"),
            () =>
            {
                Events.Add("rollback");
                Persisted.Clear();
                foreach (var pair in snapshot)
                    Persisted.Add(pair.Key, pair.Value);
                Audits.RemoveRange(auditCount, Audits.Count - auditCount);
            }
        );
        return Task.FromResult<IApplicationTransaction>(Transaction);
    }

    public Task<bool> IsGovernanceInitializedAsync(CancellationToken ct) =>
        Task.FromResult(true);

    public void RequireTransaction() =>
        Equal(true, Transaction is { Disposed: false });

    public Task<GovernanceSessionProof?> ReadCurrentAsync(CancellationToken ct)
    {
        Events.Add("proof");
        return Task.FromResult<GovernanceSessionProof?>(
            new(
                ActorId,
                Guid.NewGuid(),
                "stamp",
                1,
                Now.AddHours(-1),
                Now.AddHours(1),
                Now
            )
        );
    }

    public Task<GovernanceAuthorityAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Task.FromResult<GovernanceAuthorityAccount?>(
            new(
                ActorId,
                true,
                "stamp",
                true,
                "Admin",
                "Active",
                Now.AddDays(-3),
                false,
                false,
                null,
                1,
                new HashSet<UserManagementScope>()
            )
        );

    public Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlySet<string>>(
            new HashSet<string>(
                AccountAuthorizationPolicy.ProtectedCapabilities,
                StringComparer.Ordinal
            )
        );

    public Task<
        IReadOnlyList<GovernanceAuthorityAccount>
    > ReadAdministratorCandidatesAsync(CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<ScoringPolicyVersion> ReadActiveAsync(CancellationToken ct)
    {
        Events.Add("read:active");
        return Task.FromResult(
            Policies.Single(policy =>
                policy.Status == ScoringPolicyStatus.Active
            )
        );
    }

    public Task<IReadOnlyList<ScoringPolicyVersion>> ReadPageAsync(
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        Events.Add("read:page");
        return Task.FromResult<IReadOnlyList<ScoringPolicyVersion>>(
            Policies
                .OrderByDescending(policy => policy.VersionNumber)
                .Skip((page - 1) * pageSize)
                .Take(pageSize + 1)
                .ToArray()
        );
    }

    public Task AcquireWriteAsync(CancellationToken ct)
    {
        Events.Add("policy-lock");
        return Task.CompletedTask;
    }

    public Task<int> MaximumVersionNumberAsync(CancellationToken ct) =>
        Task.FromResult(Policies.Max(policy => policy.VersionNumber));

    public Task<ScoringPolicyVersion?> LoadAsync(
        Guid? policyId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Policies.SingleOrDefault(policy => policy.Id == policyId)
        );

    public Task<ScoringPolicyVersion> LoadActiveAsync(CancellationToken ct) =>
        Task.FromResult(
            Policies.Single(policy =>
                policy.Status == ScoringPolicyStatus.Active
            )
        );

    public void Add(ScoringPolicyVersion policy) => Policies.Add(policy);

    public void AddAudit(ScoringPolicyAudit audit)
    {
        Events.Add("audit");
        Audits.Add(audit);
    }

    public Task SaveAsync(CancellationToken ct)
    {
        Saves++;
        Events.Add(
            "flush:"
                + string.Join(
                    "/",
                    Policies
                        .OrderBy(policy => policy.VersionNumber)
                        .Select(policy => policy.Status)
                )
        );
        if (Saves == FailSaveNumber)
            throw new InvalidOperationException("Final flush failed.");
        if (
            Policies.Count(policy =>
                policy.Status == ScoringPolicyStatus.Active
            ) > 1
        )
            throw new InvalidOperationException(
                "Filtered active-policy key is occupied."
            );
        foreach (var policy in Policies)
            Persisted[policy.Id] = policy.Status;
        return Task.CompletedTask;
    }
}
