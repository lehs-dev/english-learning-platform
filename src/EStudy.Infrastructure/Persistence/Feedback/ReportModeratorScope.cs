namespace EStudy.Infrastructure.Persistence;

internal sealed class ReportModeratorScope
{
    private ReportModeratorScope() { }

    internal ReportModeratorScope(
        Guid moderatorId,
        Guid courseId,
        Guid anchorVersionId,
        Guid grantedBy,
        DateTimeOffset now
    )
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
