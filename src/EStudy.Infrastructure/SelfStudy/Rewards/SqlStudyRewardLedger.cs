using EStudy.Application.SelfStudy;
using EStudy.Domain.Engagement;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.SelfStudy.Rewards;

internal sealed class SqlStudyRewardLedger(StudyDbContext db)
    : IStudyRewardLedger
{
    public Task<bool> ContainsAsync(
        Guid learnerId,
        string sourceKey,
        CancellationToken ct
    ) =>
        db.Set<XpLedgerEntry>()
            .AnyAsync(
                entry =>
                    entry.LearnerId == learnerId
                    && entry.SourceKey == sourceKey,
                ct
            );

    public void Add(
        Guid learnerId,
        XpGrant grant,
        Guid sessionId,
        DateTimeOffset now
    ) => db.Set<XpLedgerEntry>().Add(new(learnerId, grant, sessionId, now));
}
