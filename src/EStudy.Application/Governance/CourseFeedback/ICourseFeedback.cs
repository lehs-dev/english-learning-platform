namespace EStudy.Application.Governance;

public interface ICourseFeedback
{
    Task<RatingAggregate> RatingAsync(Guid versionId, CancellationToken ct);
    Task<CourseFeedbackView> OwnAsync(Guid versionId, CancellationToken ct);
    Task<OwnCourseReviewDto> ReviewAsync(
        Guid versionId,
        ReviewInput input,
        CancellationToken ct
    );
    Task<ReportReceipt> ReportAsync(
        Guid targetId,
        bool dispute,
        ReportInput input,
        CancellationToken ct
    );
    Task<OwnReports> OwnReportsAsync(int page, CancellationToken ct);
    Task<ModerationPage> QueueAsync(
        int page,
        string? stage,
        CancellationToken ct
    );
    Task<ModerationDetail> DetailAsync(Guid id, CancellationToken ct);
    Task<ModerationItem> DecideAsync(
        Guid id,
        ModerationInput input,
        CancellationToken ct
    );
}
