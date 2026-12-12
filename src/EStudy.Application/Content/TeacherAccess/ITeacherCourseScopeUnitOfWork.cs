using EStudy.Application.Common;

namespace EStudy.Application.Content;

public interface ITeacherCourseScopeUnitOfWork
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task AcquireExclusivePublicationAsync(Guid courseId, CancellationToken ct);
    Task AdvanceAuthorizationEpochAsync(Guid teacherId, CancellationToken ct);
    void AddAudit(TeacherCourseScopeAudit audit);
    Task<bool> TrySaveAsync(CancellationToken ct);
}
