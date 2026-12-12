using EStudy.Application.Common;

namespace EStudy.Application.Engagement;

public interface IDailyPlanStore
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task<DailyPlanState?> ReadForDateAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    );
    Task<DailyPlanState?> FindForUpdateAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    );
    Task<DailyPlanState?> ReadAsync(
        Guid learnerId,
        Guid planId,
        CancellationToken ct
    );
    Task<DailyPlanReceiptSnapshot?> FindReceiptAsync(
        Guid learnerId,
        Guid requestId,
        CancellationToken ct
    );
    void Add(DailyPlanState plan);
    void Replace(DailyPlanState plan);
    void AddReceipt(
        Guid learnerId,
        Guid requestId,
        Guid planId,
        DateOnly date,
        Guid? expectedRevision
    );
    Task SaveAsync(CancellationToken ct);
}
