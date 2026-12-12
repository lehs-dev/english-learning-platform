namespace EStudy.Infrastructure.Persistence;

// Receipts are separate by command family; never persist raw body/reason twice.
internal sealed class CourseReviewReceipt
{
    private CourseReviewReceipt() { }
    internal CourseReviewReceipt(Guid userId, Guid key, Guid courseId, Guid reviewId, string hash, DateTimeOffset now)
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

internal sealed class ReportModeratorScope
{
    private ReportModeratorScope() { }
    internal ReportModeratorScope(Guid moderatorId, Guid courseId, Guid anchorVersionId, Guid grantedBy, DateTimeOffset now)
    {
        ModeratorId = moderatorId;
        CourseId = courseId;
        AnchorVersionId = anchorVersionId;
        GrantedBy = grantedBy;
        GrantedAt = now;
    }
    public Guid ModeratorId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid AnchorVersionId { get; private set; }
    public Guid GrantedBy { get; private set; }
    public DateTimeOffset GrantedAt { get; private set; }
}

internal sealed class ReportMutationReceipt
{
    private ReportMutationReceipt() { }
    internal ReportMutationReceipt(Guid actorId, Guid key, Guid reportId, string hash, Guid revision, DateTimeOffset now)
    {
        ActorId = actorId;
        RequestKey = key;
        ReportId = reportId;
        PayloadHash = hash;
        Revision = revision;
        CreatedAt = now;
    }
    public Guid ActorId { get; private set; }
    public Guid RequestKey { get; private set; }
    public Guid ReportId { get; private set; }
    public string PayloadHash { get; private set; } = null!;
    public Guid Revision { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
