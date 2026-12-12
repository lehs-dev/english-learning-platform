using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

public interface IReportRepository
{
    Task<ReportCase?> FindReplayAsync(
        Guid reporterId,
        Guid requestKey,
        CancellationToken ct
    );
    Task<int> CountRecentAsync(
        Guid reporterId,
        DateTimeOffset since,
        CancellationToken ct
    );
    void Add(ReportCase report);
    Task<ReportCase> LoadAsync(Guid reportId, CancellationToken ct);
    Task<ReportMutationReplay?> FindMutationReplayAsync(
        Guid actorId,
        Guid requestKey,
        CancellationToken ct
    );
    void AddMutationReceipt(
        Guid actorId,
        Guid requestKey,
        Guid reportId,
        string hash,
        Guid revision,
        DateTimeOffset now
    );
}
