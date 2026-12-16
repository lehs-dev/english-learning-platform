using EStudy.Application.Common;

namespace EStudy.Application.Identity.Accounts;

public interface IAccountUnitOfWork
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task AdvanceAuthorizationAsync(Guid accountId, CancellationToken ct);
    void AddAudit(AccountAuditEntry entry);
    Task SaveChangesAsync(CancellationToken ct);
    void ResetAfterFailedWrite();
}
