using EStudy.Domain.Common;

namespace EStudy.Domain.Learning;

// UC-05 (FR-04, BR-019): one enrollment pins a learner to a single
// published course version. Later sessions/progress (UC-06+) always
// hang off this enrollment; preview never creates one.
public enum EnrollmentStatus { Active, Withdrawn, Completed }

public sealed class Enrollment
{
    private Enrollment() { }
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public EnrollmentStatus Status { get; private set; }
    public DateTimeOffset EnrolledAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public Guid Revision { get; private set; }

    public static Enrollment Create(Guid id, Guid userId, Guid courseVersionId, Guid revision, DateTimeOffset enrolledAt)
    {
        if (id == Guid.Empty || userId == Guid.Empty || courseVersionId == Guid.Empty || revision == Guid.Empty)
            throw new DomainException("learning.invalid_id", "Identifiers are required.");
        return new Enrollment
        {
            Id = id,
            UserId = userId,
            CourseVersionId = courseVersionId,
            Status = EnrollmentStatus.Active,
            EnrolledAt = enrolledAt,
            Revision = revision
        };
    }
}
