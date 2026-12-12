namespace EStudy.Infrastructure.Persistence;

internal sealed class DailyPlanReceipt
{
    private DailyPlanReceipt() { }

    internal DailyPlanReceipt(
        Guid learnerId,
        Guid requestId,
        Guid planId,
        DateOnly date,
        Guid? expectedRevision
    )
    {
        LearnerId = learnerId;
        RequestId = requestId;
        PlanId = planId;
        Date = date;
        ExpectedRevision = expectedRevision;
    }

    public Guid LearnerId { get; private set; }
    public Guid RequestId { get; private set; }
    public Guid PlanId { get; private set; }
    public DateOnly Date { get; private set; }
    public Guid? ExpectedRevision { get; private set; }
}
