using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

public interface IFeedbackReportQueries
{
    Task<LearningRelationship?> FindDisputeRelationshipAsync(
        Guid targetId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    );
    Task<Guid> ReadCourseIdAsync(Guid versionId, CancellationToken ct);
    Task<ReportPageSnapshot> ReadOwnReportsAsync(
        Guid reporterId,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task<ReportPageSnapshot> ReadQueueAsync(
        Guid moderatorId,
        int page,
        int pageSize,
        ModerationStage? stage,
        CancellationToken ct
    );
    Task<ReportCase?> FindScopedAsync(
        Guid moderatorId,
        Guid reportId,
        CancellationToken ct
    );
    Task<bool> IsScopedAsync(
        Guid moderatorId,
        Guid reportId,
        CancellationToken ct
    );
    Task<IReadOnlyList<Guid>> ReadCandidateIdsAsync(
        Guid courseId,
        CancellationToken ct
    );
}
