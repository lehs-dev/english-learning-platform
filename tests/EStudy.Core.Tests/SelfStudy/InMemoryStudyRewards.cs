using EStudy.Application.SelfStudy;
using EStudy.Domain.Engagement;

namespace EStudy.Core.Tests.SelfStudy;

internal sealed class InMemoryStudyRewards : IStudyRewardLedger
{
    internal HashSet<(Guid Learner, string Key)> Grants { get; } = [];
    internal int Reads { get; private set; }

    public Task<bool> ContainsAsync(
        Guid learnerId,
        string sourceKey,
        CancellationToken ct
    )
    {
        Reads++;
        return Task.FromResult(Grants.Contains((learnerId, sourceKey)));
    }

    public void Add(
        Guid learnerId,
        XpGrant grant,
        Guid sessionId,
        DateTimeOffset now
    ) => Grants.Add((learnerId, grant.SourceKey));
}
