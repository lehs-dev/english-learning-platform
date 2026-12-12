using EStudy.Application.Common;

namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public interface IGovernanceMutationUnitOfWork
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task RequireHeldAsync(CancellationToken ct);
    Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct);
    Task<long> ReadAuthorizationEpochAsync(Guid userId, CancellationToken ct);
    Task AdvanceAuthorizationAsync(
        IReadOnlyList<Guid> userIds,
        CancellationToken ct
    );
    void AddAudit(GovernanceMutationAudit entry);
    Task SaveChangesAsync(CancellationToken ct);
}
