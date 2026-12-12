using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public interface ILeaderboardQueries
{
    Task<LeaderboardSlice> RankAsync(
        Guid learnerId,
        LeaderboardPeriod period,
        int offset,
        int pageSize,
        CancellationToken ct
    );
}
