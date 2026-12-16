using EStudy.Application.Common;
using EStudy.Application.SelfStudy;
using EStudy.Application.Site;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Site;

internal sealed class SqlSiteAnnouncementStore(StudyDbContext database)
    : ISiteAnnouncementStore
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken cancellationToken
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(
                database,
                cancellationToken
            )
        );

    public async Task<string> ReadAsync(CancellationToken cancellationToken) =>
        (
            await database
                .Set<SiteAnnouncementRow>()
                .FindAsync([1], cancellationToken)
            ?? throw SelfStudyErrors.Missing()
        ).Announcement;

    public async Task WriteAsync(
        Guid authorId,
        string announcement,
        string previousAnnouncement,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var site = await database
            .Set<SiteAnnouncementRow>()
            .FindAsync([1], cancellationToken)
            ?? throw SelfStudyErrors.Missing();
        database
            .Set<GovernanceAuditLog>()
            .Add(
                new(
                    authorId,
                    "academic.site.announcement",
                    "AcademicSite",
                    Guid.Empty,
                    now,
                    Guid.NewGuid(),
                    new { before = previousAnnouncement, after = announcement }
                )
            );
        site.Announcement = announcement;
        await database.SaveChangesAsync(cancellationToken);
    }
}
