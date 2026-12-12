using EStudy.Domain.Engagement;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DailyPlanRow
{
    private DailyPlanRow() { }
    internal DailyPlanRow(Guid learnerId, StudyDay day)
    {
        Id = Guid.NewGuid();
        LearnerId = learnerId;
        StudyDayId = day.Id;
        Date = day.Date;
        TimeZoneId = day.TimeZoneId;
        GoalMinutes = day.GoalMinutes;
        StartUtc = day.StartUtc;
        EndUtc = day.EndUtc;
        PlannerVersion = DailyPlanner.Version;
        DurationVersion = PlanDurationV1.Version;
    }
    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public Guid StudyDayId { get; private set; }
    public DateOnly Date { get; private set; }
    public string TimeZoneId { get; private set; } = null!;
    public int GoalMinutes { get; private set; }
    public DateTimeOffset StartUtc { get; private set; }
    public DateTimeOffset EndUtc { get; private set; }
    public string PlannerVersion { get; private set; } = null!;
    public string DurationVersion { get; private set; } = null!;
    public Guid Revision { get; private set; }
    public string StateJson { get; private set; } = null!;
    internal void Replace(string stateJson)
    {
        StateJson = stateJson;
        Revision = Guid.NewGuid();
    }
}

internal sealed class DailyPlanReceipt
{
    private DailyPlanReceipt() { }
    internal DailyPlanReceipt(Guid learnerId, Guid requestId, Guid planId, DateOnly date, Guid? expectedRevision)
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
