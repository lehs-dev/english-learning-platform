using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Feedback;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Feedback;

internal sealed class SqlReportRepository(StudyDbContext db) : IReportRepository
{
    public Task<ReportCase?> FindReplayAsync(
        Guid reporterId,
        Guid requestKey,
        CancellationToken ct
    ) =>
        db.Set<ReportCase>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                report =>
                    report.ReporterId == reporterId
                    && report.RequestKey == requestKey,
                ct
            );

    public Task<int> CountRecentAsync(
        Guid reporterId,
        DateTimeOffset since,
        CancellationToken ct
    ) =>
        db.Set<ReportCase>()
            .CountAsync(
                report =>
                    report.ReporterId == reporterId && report.CreatedAt > since,
                ct
            );

    public void Add(ReportCase report) => db.Set<ReportCase>().Add(report);

    public Task<ReportCase> LoadAsync(Guid reportId, CancellationToken ct) =>
        db.Set<ReportCase>()
            .AsTracking()
            .SingleAsync(report => report.Id == reportId, ct);

    public Task<ReportMutationReplay?> FindMutationReplayAsync(
        Guid actorId,
        Guid requestKey,
        CancellationToken ct
    ) =>
        db.Set<ReportMutationReceipt>()
            .AsNoTracking()
            .Where(receipt =>
                receipt.ActorId == actorId && receipt.RequestKey == requestKey
            )
            .Select(receipt => new ReportMutationReplay(
                receipt.ReportId,
                receipt.PayloadHash
            ))
            .SingleOrDefaultAsync(ct);

    public void AddMutationReceipt(
        Guid actorId,
        Guid requestKey,
        Guid reportId,
        string hash,
        Guid revision,
        DateTimeOffset now
    ) =>
        db.Set<ReportMutationReceipt>()
            .Add(new(actorId, requestKey, reportId, hash, revision, now));
}
