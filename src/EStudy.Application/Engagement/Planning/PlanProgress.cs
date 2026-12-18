namespace EStudy.Application.Engagement.Planning;

public sealed record PlanProgress(
    DateOnly AsOf,
    IReadOnlyList<TaskProgress> Tasks
)
{
    public int Total => Tasks.Count(t => !t.Exempt);
    public int Completed => Tasks.Count(t => t.CompletedAttemptId.HasValue);
    public decimal Percent =>
        Total == 0 ? 0 : Math.Round(100m * Completed / Total, 2);
    public IEnumerable<TaskProgress> Overdue =>
        Tasks.Where(t =>
            !t.Exempt && t.StudyDate < AsOf && t.CompletedAttemptId == null
        );
    public IEnumerable<TaskProgress> Today =>
        Tasks.Where(t => !t.Exempt && t.StudyDate == AsOf);
    public IEnumerable<TaskProgress> Upcoming =>
        Tasks.Where(t =>
            !t.Exempt && t.StudyDate > AsOf && t.CompletedAttemptId == null
        );
    public IEnumerable<TaskProgress> Early =>
        Tasks.Where(t => t.CompletedOn < t.StudyDate);
}
