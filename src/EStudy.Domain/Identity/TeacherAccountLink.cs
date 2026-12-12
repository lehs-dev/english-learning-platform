using EStudy.Domain.Common;

namespace EStudy.Domain.Identity;

// Immutable partnership identity, never a permission or authentication credential.
public sealed class TeacherAccountLink
{
    private TeacherAccountLink() { }

    public TeacherAccountLink(Guid learnerId, Guid teacherId, DateTimeOffset at)
    {
        if (
            learnerId == Guid.Empty
            || teacherId == Guid.Empty
            || learnerId == teacherId
        )
            throw new DomainException(
                "identity.invalid_partnership_link",
                "Distinct Learner and Teacher accounts are required."
            );
        LearnerId = learnerId;
        TeacherId = teacherId;
        CreatedAt = at.ToUniversalTime();
    }

    public Guid LearnerId { get; private set; }
    public Guid TeacherId { get; private set; }
    public string LearnerKind { get; private set; } = "Learner";
    public string TeacherKind { get; private set; } = "Teacher";
    public DateTimeOffset CreatedAt { get; private set; }
}
