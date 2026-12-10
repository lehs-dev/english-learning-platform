namespace EStudy.Application.Governance;

public sealed record RatingAggregate(int Count, decimal? Average);
public sealed record CourseFeedbackView(Guid CourseId, bool CanReview, OwnCourseReviewDto? Review, RatingAggregate Rating);
public sealed record ReviewInput(Guid ExpectedAccountId, Guid RequestKey, Guid? ExpectedRevision, int Rating, string? Body);
public sealed record ReportInput(Guid ExpectedAccountId, Guid RequestKey, string? Reason);
public sealed record ReportReceipt(Guid Id, string Kind, Guid CourseId, string Stage, Guid Revision, DateTimeOffset CreatedAt, DateTimeOffset? ResolvedAt);
public sealed record OwnReports(IReadOnlyList<ReportReceipt> Items, int Total, int Page, int PageSize);
public sealed record ModerationItem(Guid Id, string Kind, Guid CourseId, string Stage, bool AssignedToMe,
    Guid Revision, DateTimeOffset CreatedAt, DateTimeOffset? ResolvedAt);
public sealed record ModerationPage(IReadOnlyList<ModerationItem> Items, int Total, int Page, int PageSize);
public sealed record ModeratorCandidate(Guid Id, string Label);
public sealed record DisputeRemediation(string Action, Guid TargetRevision);
public sealed record ModerationDetail(ModerationItem Item, string? Reason, string? DecisionReason, string? Outcome,
    IReadOnlyList<ModeratorCandidate> Candidates, bool CanAssign, bool CanInvestigate, bool CanResolve, bool CanDismiss, IReadOnlyList<DisputeRemediation> Remediations);
public sealed record ModerationInput(Guid ExpectedAccountId, Guid RequestKey, Guid ExpectedRevision, string? Action,
    string? Reason, string? Outcome, Guid? AssigneeId, string? Remediation = null, Guid? ExpectedTargetRevision = null);

public interface ICourseFeedback
{
    Task<RatingAggregate> RatingAsync(Guid versionId, CancellationToken ct);
    Task<CourseFeedbackView> OwnAsync(Guid versionId, CancellationToken ct);
    Task<OwnCourseReviewDto> ReviewAsync(Guid versionId, ReviewInput input, CancellationToken ct);
    Task<ReportReceipt> ReportAsync(Guid targetId, bool dispute, ReportInput input, CancellationToken ct);
    Task<OwnReports> OwnReportsAsync(int page, CancellationToken ct);
    Task<ModerationPage> QueueAsync(int page, string? stage, CancellationToken ct);
    Task<ModerationDetail> DetailAsync(Guid id, CancellationToken ct);
    Task<ModerationItem> DecideAsync(Guid id, ModerationInput input, CancellationToken ct);
}
