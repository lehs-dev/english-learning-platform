namespace EStudy.Application.Learning.Attempts;

public sealed record AttemptAccess(
    long VersionId,
    string VersionState,
    bool ActiveLearner,
    bool Visible,
    bool HasIssues,
    long? ClassId,
    string? ClassState,
    bool Enrolled,
    bool PreviousIncomplete
)
{
    public bool CanStudy =>
        ActiveLearner
        && Visible
        && !HasIssues
        && !PreviousIncomplete
        && (ClassId is null || Enrolled && ClassState is "Open" or "Closed")
        && VersionState is "Live" or "Retired";
}
