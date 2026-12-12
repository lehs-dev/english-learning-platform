using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Domain.Engagement;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class GovernedModeration(
    StudyDbContext db,
    MfaSessionContext session,
    GovernanceAuthority authority,
    EngagementModerationAuthority scope,
    EngagementModerationStore store
) : IGovernedModeration
{
    public async Task<ModerationView> ReadAsync(
        Guid learnerId,
        int page,
        CancellationToken ct
    )
    {
        const int size = 30;
        if (page < 1 || page > int.MaxValue / size)
            throw new UseCaseException(
                400,
                "identity.invalid_page",
                "Invalid page."
            );
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.AdminAccess,
            false,
            false,
            ct
        );
        if (
            !actor.Grants.Contains(Permissions.ReverseXp)
            && !actor.Grants.Contains(Permissions.ExcludeLeaderboard)
            && !actor.Grants.Contains(Permissions.ReinstateLeaderboard)
        )
            throw GovernanceAuthority.Denied();
        await scope.RequireTargetAsync(actor, learnerId, ct);
        var ledger = db.Set<XpLedgerEntry>().AsNoTracking();
        var grants = await ledger
            .Where(x =>
                x.LearnerId == learnerId && x.Kind != XpGrantKind.Reversal
            )
            .OrderByDescending(x => x.OccurredAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * size)
            .Take(size + 1)
            .Select(x => new
            {
                x.Id,
                x.Kind,
                x.Delta,
                x.OccurredAt,
                Reversed = ledger.Any(r => r.OriginalGrantId == x.Id),
            })
            .ToListAsync(ct);
        var events = db.Set<LeaderboardModerationEvent>().AsNoTracking();
        var current = await events.SingleOrDefaultAsync(
            x =>
                x.LearnerId == learnerId
                && !events.Any(n => n.PreviousEventId == x.Id),
            ct
        );
        await tx.CommitAsync(ct);
        return new(
            learnerId,
            grants
                .Take(size)
                .Select(x => new ModerationGrant(
                    x.Id,
                    x.Kind.ToString(),
                    x.Delta,
                    x.OccurredAt,
                    x.Reversed
                ))
                .ToArray(),
            current?.Id,
            current?.Excluded ?? false,
            page,
            grants.Count > size
        );
    }

    public async Task<ReversalReceipt> ReverseAsync(
        Guid learnerId,
        Guid originalId,
        Guid requestId,
        string reason,
        CancellationToken ct
    )
    {
        var actor = await session.ReadAsync()
            ?? throw GovernanceAuthority.Denied();
        var reversal = await store.ReverseAsync(
            actor.UserId,
            learnerId,
            originalId,
            requestId,
            reason,
            ct
        );
        return new(
            reversal.Id,
            reversal.OriginalGrantId!.Value,
            reversal.Delta,
            reversal.OccurredAt
        );
    }

    public async Task<ExclusionReceipt> ChangeAsync(
        Guid learnerId,
        Guid requestId,
        Guid? expectedEventId,
        bool exclude,
        string reason,
        CancellationToken ct
    )
    {
        var actor = await session.ReadAsync()
            ?? throw GovernanceAuthority.Denied();
        var change = await store.ChangeExclusionAsync(
            actor.UserId,
            learnerId,
            requestId,
            expectedEventId,
            exclude,
            reason,
            ct
        );
        return new(change.Id, change.Excluded);
    }
}
