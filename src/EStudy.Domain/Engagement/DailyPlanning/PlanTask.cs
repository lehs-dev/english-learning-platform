namespace EStudy.Domain.Engagement;

public sealed record PlanTask(
    Guid Id,
    PlanCandidate Target,
    DateTimeOffset AddedAt,
    string Status,
    Guid? CompletionFactId = null,
    string? Reason = null
)
{
    public bool IsTerminal() => Status is "Completed" or "Unavailable";
}
