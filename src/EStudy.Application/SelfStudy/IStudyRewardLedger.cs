using EStudy.Domain.Engagement;

namespace EStudy.Application.SelfStudy;

public interface IStudyRewardLedger
{
    Task<bool> ContainsAsync(
        Guid learnerId,
        string sourceKey,
        CancellationToken ct
    );
    void Add(Guid learnerId, XpGrant grant, Guid sessionId, DateTimeOffset now);
}
