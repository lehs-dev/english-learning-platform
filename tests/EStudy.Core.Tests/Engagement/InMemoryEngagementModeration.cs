using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Engagement;

namespace EStudy.Core.Tests.Engagement;

internal sealed class InMemoryEngagementModeration
    : IEngagementModerationStore,
        IEngagementModerationIdentity,
        IStudyDayTransactions,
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
        "d2650acb-632e-4e63-9656-8a647375b09c"
    );
    internal readonly Guid LearnerId = Guid.Parse(
        "a4ed71e3-b28f-4ccf-bfb3-e5bbfb157309"
    );
    internal readonly List<string> Events = [];
    internal readonly List<TestApplicationTransaction> Transactions = [];
    internal readonly HashSet<string> Grants =
    [
        Permissions.AdminAccess,
        Permissions.ReverseXp,
        Permissions.ExcludeLeaderboard,
        Permissions.ReinstateLeaderboard,
    ];
    internal readonly HashSet<UserManagementScope> Scopes =
    [
        UserManagementScope.AllLearners,
    ];
    internal readonly HashSet<string> TargetGrants = [];
    internal readonly List<XpReversalWrite> Reversals = [];
    internal readonly List<LeaderboardModerationState> Exclusions = [];
    internal readonly List<GovernanceMutationAudit> Audits = [];
    internal readonly List<ModerationGrant> PageGrants = [];
    internal MfaSessionIdentity? Ticket;
    internal GovernanceSessionProof Proof;
    internal XpModerationEntry Original;
    internal XpModerationEntry? ReplayOverride;
    internal bool ExistingReversal;
    internal bool HasProfile = true;
    internal bool IsLearner = true;
    internal bool SaveSucceeds = true;
    internal int Saves;
    internal EngagementModerationService Service { get; }

    internal InMemoryEngagementModeration()
    {
        Ticket = new(ActorId, Guid.NewGuid(), "stamp", Now.AddHours(1));
        Proof = new(
            ActorId,
            Ticket.SessionId,
            "stamp",
            1,
            Now.AddHours(-1),
            Now.AddHours(1),
            Now
        );
        Original = new(
            Guid.NewGuid(),
            LearnerId,
            XpGrantKind.LessonCompleted,
            20,
            Now.AddDays(-1)
        );
        var authority = new AccountGovernanceAuthority(
            this,
            this,
            new TestClock(Now)
        );
        Service = new(
            this,
            this,
            this,
            authority,
            new(this, authority),
            new TestClock(Now)
        );
    }

    public bool HasTransaction =>
        Transactions.LastOrDefault() is { Disposed: false };

    public Task<IApplicationTransaction> BeginSharedGovernanceAsync(
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("security");
        var reversals = Reversals.Count;
        var exclusions = Exclusions.Count;
        var audits = Audits.Count;
        var transaction = new TestApplicationTransaction(
            () => Events.Add("commit"),
            () =>
            {
                Events.Add("rollback");
                Reversals.RemoveRange(reversals, Reversals.Count - reversals);
                Exclusions.RemoveRange(
                    exclusions,
                    Exclusions.Count - exclusions
                );
                Audits.RemoveRange(audits, Audits.Count - audits);
            }
        );
        Transactions.Add(transaction);
        return Task.FromResult<IApplicationTransaction>(transaction);
    }

    public Task AcquireAsync(Guid learnerId, CancellationToken ct)
    {
        Events.Add("study-day-lock");
        return Task.CompletedTask;
    }

    public Task<MfaSessionIdentity?> ReadSessionAsync()
    {
        Events.Add("ticket");
        return Task.FromResult(Ticket);
    }

    public Task<bool> HasLearnerStateAsync(Guid learnerId, CancellationToken ct)
    {
        Events.Add("target:state");
        return Task.FromResult(IsLearner);
    }

    public Task<bool> HasNonLearnerStateAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        Events.Add("target:nonlearner");
        return Task.FromResult(!IsLearner);
    }

    public Task<bool> HasLearningProfileAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        Events.Add("target:profile");
        return Task.FromResult(HasProfile);
    }

    public Task<IReadOnlySet<string>> ReadGovernanceGrantsAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        Events.Add("target:grants");
        return Task.FromResult<IReadOnlySet<string>>(TargetGrants);
    }

    public Task<IReadOnlyList<ModerationGrant>> ReadGrantsAsync(
        Guid learnerId,
        int offset,
        int take,
        CancellationToken ct
    )
    {
        Events.Add($"page:{offset}:{take}");
        return Task.FromResult<IReadOnlyList<ModerationGrant>>(
            PageGrants.Skip(offset).Take(take).ToArray()
        );
    }

    public Task<XpModerationEntry?> ReadOriginalAsync(
        Guid learnerId,
        Guid originalId,
        CancellationToken ct
    )
    {
        Events.Add("original");
        return Task.FromResult<XpModerationEntry?>(
            Original.Id == originalId && Original.LearnerId == learnerId
                ? Original
                : null
        );
    }

    public Task<XpModerationEntry?> FindReversalReplayAsync(
        Guid actorId,
        Guid requestId,
        CancellationToken ct
    )
    {
        Events.Add("replay:reversal");
        var row = Reversals.SingleOrDefault(write =>
            write.Reversal.ActorId == actorId
            && write.Reversal.RequestId == requestId
        );
        return Task.FromResult(
            ReplayOverride
                ?? (
                    row is null
                        ? null
                        : new XpModerationEntry(
                            row.Id,
                            row.LearnerId,
                            XpGrantKind.Reversal,
                            row.Reversal.Delta,
                            row.OccurredAt,
                            row.Reversal.OriginalId,
                            actorId,
                            requestId,
                            row.Reversal.Reason
                        )
                )
        );
    }

    public Task<bool> HasReversalAsync(Guid originalId, CancellationToken ct)
    {
        Events.Add("reversal:exists");
        return Task.FromResult(
            ExistingReversal
                || Reversals.Any(write =>
                    write.Reversal.OriginalId == originalId
                )
        );
    }

    public Task<LeaderboardModerationState?> FindExclusionReplayAsync(
        Guid actorId,
        Guid requestId,
        CancellationToken ct
    )
    {
        Events.Add("replay:exclusion");
        return Task.FromResult(
            Exclusions.SingleOrDefault(row =>
                row.ActorId == actorId && row.RequestId == requestId
            )
        );
    }

    public Task<LeaderboardModerationState?> ReadCurrentExclusionAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        Events.Add("exclusion:current");
        return Task.FromResult(
            Exclusions.SingleOrDefault(row =>
                row.LearnerId == learnerId
                && !Exclusions.Any(next => next.PreviousEventId == row.Id)
            )
        );
    }

    public void AddReversal(XpReversalWrite reversal)
    {
        Events.Add("reversal:add");
        Reversals.Add(reversal);
    }

    public void AddExclusion(LeaderboardModerationState change)
    {
        Events.Add("exclusion:add");
        Exclusions.Add(change);
    }

    public void AddAudit(GovernanceMutationAudit audit)
    {
        Events.Add("audit");
        Audits.Add(audit);
    }

    public Task<bool> TrySaveAsync(CancellationToken ct)
    {
        Events.Add("save");
        Saves++;
        if (!SaveSucceeds)
            Events.Add("tracking:clear");
        return Task.FromResult(SaveSucceeds);
    }

    public void RequireTransaction()
    {
        Events.Add("authority:transaction");
        if (!HasTransaction)
            throw new InvalidOperationException();
    }

    public Task<GovernanceSessionProof?> ReadCurrentAsync(CancellationToken ct)
    {
        Events.Add("proof");
        return Task.FromResult<GovernanceSessionProof?>(Proof);
    }

    public Task<GovernanceAuthorityAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("account");
        return Task.FromResult<GovernanceAuthorityAccount?>(
            new(
                ActorId,
                true,
                "stamp",
                true,
                "Admin",
                "Active",
                Now.AddDays(-1),
                false,
                false,
                null,
                1,
                Scopes
            )
        );
    }

    public Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("grants");
        return Task.FromResult<IReadOnlySet<string>>(Grants);
    }

    public Task<
        IReadOnlyList<GovernanceAuthorityAccount>
    > ReadAdministratorCandidatesAsync(CancellationToken ct) =>
        throw new NotSupportedException();
}
