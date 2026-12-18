using EStudy.Application.Common;
using EStudy.Domain.Engagement.Planning;

namespace EStudy.Application.Engagement.Planning;

public sealed class XpService(
    IPlatformSession session,
    IXpStore xp,
    TimeProvider clock
)
{
    public Task<XpAward> ReverseAsync(
        Guid admin,
        long grantId,
        Guid requestId,
        string reason,
        CancellationToken ct
    ) =>
        ReceiptRetry.RunAsync(
            session,
            () => ReverseOnceAsync(admin, grantId, requestId, reason, ct),
            ct
        );

    private async Task<XpAward> ReverseOnceAsync(
        Guid admin,
        long grantId,
        Guid requestId,
        string reason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"xp:{admin:D}:{requestId:D}", ct);
        await session.RequireAsync(admin, "engagement.xp.reverse", ct);
        var previous = await xp.ReversalAsync(admin, requestId, ct);
        if (previous != null)
        {
            if (
                previous.OriginalGrantId != grantId
                || previous.ModerationReason != reason?.Trim()
            )
                throw new UseCaseException(
                    409,
                    "xp.conflicting_request",
                    "The request was already used for a different reversal."
                );
            await tx.CommitAsync(ct);
            return previous;
        }
        var grant = await xp.GrantAsync(grantId, ct)
            ?? throw new UseCaseException(
                404,
                "xp.missing",
                "Grant not found."
            );
        await session.LockAsync($"learner:{grant.LearnerId:D}", ct);
        if (await xp.ReversedAsync(grantId, ct))
            throw new UseCaseException(
                409,
                "xp.already_reversed",
                "This grant was already reversed."
            );
        var reversal = grant.Reverse(
            admin,
            requestId,
            reason,
            clock.GetUtcNow().UtcDateTime
        );
        xp.Add(reversal);
        session.Audit(
            admin,
            "xp.reverse",
            "XpEvent",
            grantId.ToString(),
            reversal.ModerationReason is { Length: > 600 } text
                ? text[..600]
                : reversal.ModerationReason,
            reversal.AwardedAt
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return reversal;
    }

    public async Task<LevelSummary> LevelAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(learner, "study.learn", ct);
        var result = await xp.LevelAsync(learner, ct)
            ?? throw new UseCaseException(
                404,
                "xp.missing",
                "Level not found."
            );
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<IReadOnlyList<LevelSummary>> RankingAsync(
        Guid learner,
        int count,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(learner, "study.learn", ct);
        var result = await xp.RankingAsync(Math.Clamp(count, 1, 100), ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<IReadOnlyList<XpAward>> HistoryAsync(
        Guid actor,
        Guid learner,
        DateOnly date,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(
            actor,
            actor == learner ? "study.learn" : "engagement.xp.reverse",
            ct
        );
        var result = await xp.HistoryAsync(learner, date, ct);
        await tx.CommitAsync(ct);
        return result;
    }
}
