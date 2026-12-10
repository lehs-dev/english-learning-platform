using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class TeacherGuidanceTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;
    private static TeacherOffering Offering(int? capacity) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), capacity, true, At);
    private static Enrollment EnrollmentFor(Guid learner) => Enrollment.Create(Guid.NewGuid(), learner, Guid.NewGuid(), Guid.NewGuid(), At);

    [Fact]
    public void CapacityReductionAndCloseDoNotMutateExistingConsent()
    {
        var offering = Offering(2);
        var enrollment = EnrollmentFor(Guid.NewGuid());
        var relation = new LearningRelationship(Guid.NewGuid(), offering, enrollment, offering.Revision,
            Guid.NewGuid(), " Learner alias ", "Teacher", 1, 0, At);
        var initial = offering.Revision;
        Assert.True(offering.HasSeat(1));
        offering.Change(initial, Guid.NewGuid(), 1, false);
        Assert.False(offering.HasSeat(2));
        Assert.False(offering.IsOpen);
        Assert.Null(relation.EndedAt);
        Assert.Equal(initial, relation.OfferingRevisionAtJoin);
        Assert.Equal("Learner alias", relation.Alias);
        Assert.Throws<DomainException>(() => offering.Change(initial, Guid.NewGuid(), null, true));
        offering.Change(offering.Revision, Guid.NewGuid(), null, true);
        Assert.True(offering.HasSeat(100));
        Assert.Throws<DomainException>(() => Offering(0));
    }

    [Fact]
    public void EndAndRevokePreservePinnedEnrollmentAndImmutableConsent()
    {
        var offering = Offering(null);
        var enrollment = EnrollmentFor(Guid.NewGuid());
        var relation = new LearningRelationship(Guid.NewGuid(), offering, enrollment, offering.Revision,
            Guid.NewGuid(), "Alias", "Teacher", 5, 2, At);
        Assert.Throws<DomainException>(() => relation.End(relation.Revision, Guid.NewGuid(), Guid.NewGuid(), "foreign", At));
        Assert.Throws<DomainException>(() => relation.End(relation.Revision, Guid.NewGuid(), offering.TeacherId, null, At));
        var oldRevision = relation.Revision;
        relation.Revoke(Guid.NewGuid(), At.AddMinutes(1));
        Assert.Equal("Revoked", relation.EndKind);
        Assert.Equal(enrollment.Id, relation.EnrollmentId);
        Assert.Equal(enrollment.CourseVersionId, relation.CourseVersionId);
        Assert.Equal(At, relation.ConsentedAt);
        Assert.Equal(At, relation.ActivatedAt);
        Assert.Throws<DomainException>(() => relation.End(oldRevision, Guid.NewGuid(), enrollment.UserId, null, At.AddMinutes(2)));
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
    }
}
