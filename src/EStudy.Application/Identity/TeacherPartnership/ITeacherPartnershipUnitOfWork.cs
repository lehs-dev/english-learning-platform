using EStudy.Application.Common;
using EStudy.Application.Identity.AccountAdministration.Mutations;

namespace EStudy.Application.Identity.TeacherPartnership;

public interface ITeacherPartnershipUnitOfWork
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task AcquireApplicationAsync(Guid learnerId, CancellationToken ct);
    Task AdvanceAuthorizationAsync(Guid userId, CancellationToken ct);
    void AddNotice(
        Guid learnerId,
        Guid applicationId,
        string kind,
        DateTimeOffset now
    );
    void AddAudit(GovernanceMutationAudit entry);
    Task SaveAsync(CancellationToken ct);
}
