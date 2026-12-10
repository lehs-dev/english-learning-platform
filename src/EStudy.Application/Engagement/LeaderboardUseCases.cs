using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed record RankedLearner(long Rank, string DisplayName, long Xp, bool IsYou);
public sealed record LeaderboardSlice(IReadOnlyList<RankedLearner> Items, RankedLearner? You, bool HasMore);
public sealed record LeaderboardView(Guid AccountId, string Period, DateTimeOffset? StartsAtUtc, DateTimeOffset? EndsAtUtc,
    int Page, IReadOnlyList<RankedLearner> Items, RankedLearner? You, bool HasMore);

public interface ILeaderboardQueries
{
    Task<LeaderboardSlice> RankAsync(Guid learnerId, LeaderboardPeriod period, int offset, int pageSize, CancellationToken ct);
}

public sealed class LeaderboardUseCases(ILeaderboardQueries queries, LearnerOnboarding onboarding, TimeProvider clock)
{
    private const int PageSize = 20;

    public async Task<LeaderboardView> GetAsync(Actor actor, string? period, int page, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (page is < 1 or > 1000)
            throw new UseCaseException(400, "leaderboard.invalid_page", "Choose a page from 1 to 1,000.");
        var token = period?.Trim().ToLowerInvariant() ?? "daily";
        var kind = token switch
        {
            "daily" => LeaderboardPeriodKind.Daily,
            "weekly" => LeaderboardPeriodKind.Weekly,
            "monthly" => LeaderboardPeriodKind.Monthly,
            "all-time" => LeaderboardPeriodKind.AllTime,
            _ => throw new UseCaseException(400, "leaderboard.invalid_period", "Choose daily, weekly, monthly or all-time.")
        };
        var window = LeaderboardPeriod.At(kind, clock.GetUtcNow());
        var result = await queries.RankAsync(actor.Id, window, (page - 1) * PageSize, PageSize, ct);
        return new(actor.Id, token, window.StartUtc, window.EndUtcExclusive, page, result.Items, result.You, result.HasMore);
    }
}
