using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Domain.Engagement;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlDailyPlanStore(StudyDbContext db) : IDailyPlanStore
{
    private DbSet<DailyPlanRow> Plans => db.Set<DailyPlanRow>();

    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public async Task<DailyPlanState?> ReadForDateAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    )
    {
        var row = await Plans
            .AsNoTracking()
            .SingleOrDefaultAsync(
                plan => plan.LearnerId == learnerId && plan.Date == date,
                ct
            );
        return row is null ? null : DailyPlanStorage.Read(row);
    }

    public async Task<DailyPlanState?> FindForUpdateAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    )
    {
        var row = await Plans.SingleOrDefaultAsync(
            plan => plan.LearnerId == learnerId && plan.Date == date,
            ct
        );
        return row is null ? null : DailyPlanStorage.Read(row);
    }

    public async Task<DailyPlanState?> ReadAsync(
        Guid learnerId,
        Guid planId,
        CancellationToken ct
    )
    {
        var row = await Plans
            .AsNoTracking()
            .SingleOrDefaultAsync(
                plan => plan.LearnerId == learnerId && plan.Id == planId,
                ct
            );
        return row is null ? null : DailyPlanStorage.Read(row);
    }

    public async Task<DailyPlanReceiptSnapshot?> FindReceiptAsync(
        Guid learnerId,
        Guid requestId,
        CancellationToken ct
    )
    {
        var receipt = await db.Set<DailyPlanReceipt>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item =>
                    item.LearnerId == learnerId && item.RequestId == requestId,
                ct
            );
        return receipt is null
            ? null
            : new(receipt.PlanId, receipt.Date, receipt.ExpectedRevision);
    }

    public void Add(DailyPlanState plan) => Plans.Add(new DailyPlanRow(plan));

    public void Replace(DailyPlanState plan) =>
        Plans
            .Local.Single(row =>
                row.Id == plan.Id && row.LearnerId == plan.LearnerId
            )
            .Apply(plan);

    public void AddReceipt(
        Guid learnerId,
        Guid requestId,
        Guid planId,
        DateOnly date,
        Guid? expectedRevision
    ) =>
        db.Set<DailyPlanReceipt>()
            .Add(new(learnerId, requestId, planId, date, expectedRevision));

    public async Task SaveAsync(CancellationToken ct) =>
        await db.SaveChangesAsync(ct);
}
