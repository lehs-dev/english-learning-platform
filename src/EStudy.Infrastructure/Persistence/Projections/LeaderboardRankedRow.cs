namespace EStudy.Infrastructure.Persistence;

internal sealed class LeaderboardRankedRow
{
    public Guid LearnerId { get; init; }
    public long Score { get; init; }
    public string? DisplayName { get; init; }
    public long Rank { get; init; }
    public long Position { get; init; }
}
