using EStudy.Application.Engagement;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DailyPlanRow
{
    private DailyPlanRow() { }

    internal DailyPlanRow(DailyPlanState state)
    {
        Id = state.Id;
        LearnerId = state.LearnerId;
        StudyDayId = state.StudyDayId;
        Date = state.Date;
        TimeZoneId = state.TimeZoneId;
        GoalMinutes = state.GoalMinutes;
        StartUtc = state.StartUtc;
        EndUtc = state.EndUtc;
        PlannerVersion = state.PlannerVersion;
        DurationVersion = state.DurationVersion;
        Apply(state);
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

    internal void Apply(DailyPlanState state)
    {
        StateJson = DailyPlanStorage.Encode(state.Selection);
        Revision = state.Revision;
    }
}
