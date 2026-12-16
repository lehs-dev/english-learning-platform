using EStudy.Application.Common;
using EStudy.Application.Content;

namespace EStudy.Application.Learning;

public interface ITeacherGuidanceUnitOfWork
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct);
    Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    );
    void AddAudit(
        Guid? actorId,
        string action,
        string targetType,
        Guid targetId,
        Guid revision,
        object details,
        DateTimeOffset now
    );
    Task<bool> TrySaveAsync(CancellationToken ct);
}
