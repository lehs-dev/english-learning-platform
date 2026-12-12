using EStudy.Application.Common;

namespace EStudy.Application.Engagement;

public interface IStudyDayTransactions
{
    bool HasTransaction { get; }
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task<IApplicationTransaction> BeginSharedGovernanceAsync(
        CancellationToken ct
    );
    Task AcquireAsync(Guid learnerId, CancellationToken ct);
}
