namespace EStudy.Domain.Content;

// Membership is historical evidence, not an authorization grant.
// OriginVersionId identifies the actual first known contribution in lineage.
public sealed class CourseContributor
{
    private CourseContributor() { }

    internal CourseContributor(
        Guid versionId,
        Guid userId,
        Guid originVersionId
    )
    {
        CourseVersionId = versionId;
        UserId = userId;
        OriginVersionId = originVersionId;
    }

    public Guid CourseVersionId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid OriginVersionId { get; private set; }
}
