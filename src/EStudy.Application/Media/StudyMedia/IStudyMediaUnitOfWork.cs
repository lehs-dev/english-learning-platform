using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Domain.Content;
using EStudy.Domain.Media;

namespace EStudy.Application.Media;

public interface IStudyMediaUnitOfWork
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    );
    void Remove(VideoAttachment attachment);
    void AddAudit(
        Guid actorId,
        string action,
        Guid targetId,
        DateTimeOffset now,
        Guid correlationId,
        object details
    );
    Task SaveAsync(CancellationToken ct);
}
