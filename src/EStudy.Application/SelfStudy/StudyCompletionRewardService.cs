using EStudy.Domain.Engagement;
using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public sealed class StudyCompletionRewardService(IStudyRewardLedger ledger)
    : IStudyCompletionRewards
{
    public async Task<int> GrantAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (session.XpReason != StudyRewardReason.Completion)
            return 0;
        var grant = XpGrant.SelfStudyCompleted(session.Activity.CompletionKey);
        if (await ledger.ContainsAsync(learnerId, grant.SourceKey, ct))
            return 0;
        ledger.Add(learnerId, grant, session.Id, now);
        return grant.Delta;
    }
}
