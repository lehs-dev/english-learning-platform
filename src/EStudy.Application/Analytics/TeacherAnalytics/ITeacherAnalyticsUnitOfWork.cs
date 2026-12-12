using EStudy.Application.Content;

namespace EStudy.Application.Analytics;

public interface ITeacherAnalyticsUnitOfWork
{
    Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    );
    void AddAudit(TeacherAnalyticsAudit audit);
    Task SaveAsync(CancellationToken ct);
}
