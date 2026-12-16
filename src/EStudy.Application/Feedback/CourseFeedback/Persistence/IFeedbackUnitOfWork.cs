using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

public interface IFeedbackUnitOfWork
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct);
    Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    );
    void AddAudit(FeedbackAuditEntry entry);
    Task SaveAsync(CancellationToken ct);
}
