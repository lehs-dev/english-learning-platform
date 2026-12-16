using EStudy.Application.Common;

namespace EStudy.Application.Discussions;

public interface IDiscussionUnitOfWork
{
    Task<IApplicationTransaction> BeginModerationAsync(
        CancellationToken cancellationToken
    );
    void AddAudit(DiscussionAuditEntry entry);
    Task SaveNewAsync(CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    void ResetAfterFailedWrite();
}
