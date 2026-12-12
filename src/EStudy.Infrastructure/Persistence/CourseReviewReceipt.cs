namespace EStudy.Infrastructure.Persistence;

// Receipts are separate by command family; never persist raw body/reason twice.
internal sealed class CourseReviewReceipt
{
    private CourseReviewReceipt() { }

    internal CourseReviewReceipt(
        Guid userId,
        Guid key,
        Guid courseId,
        Guid reviewId,
        string hash,
        DateTimeOffset now
    )
    {
        UserId = userId;
        RequestKey = key;
        CourseId = courseId;
        ReviewId = reviewId;
        PayloadHash = hash;
        CreatedAt = now;
    }

    public Guid UserId { get; private set; }
    public Guid RequestKey { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid ReviewId { get; private set; }
    public string PayloadHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
}
