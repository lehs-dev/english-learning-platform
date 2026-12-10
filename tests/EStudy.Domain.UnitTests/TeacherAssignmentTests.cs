using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class TeacherAssignmentTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;
    private static LearningRelationship Relation()
    {
        var offering = new TeacherOffering(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, true, At);
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), At);
        return new(Guid.NewGuid(), offering, enrollment, offering.Revision, Guid.NewGuid(), "Alias", "Teacher", 0, 0, At);
    }

    [Fact]
    public void RequiresExactActiveRelationAndScoredLessonForPassed()
    {
        var r = Relation();
        var lesson = Guid.NewGuid();
        Assert.Throws<DomainException>(() => new TeacherAssignment(Guid.NewGuid(), r, Guid.NewGuid(), lesson, "Do it", null, false, false, null, At));
        Assert.Throws<DomainException>(() => new TeacherAssignment(Guid.NewGuid(), r, r.Revision, lesson, "Do it", null, true, false, null, At));
        Assert.Throws<DomainException>(() => new TeacherAssignment(Guid.NewGuid(), r, r.Revision, lesson, " ", null, false, true, null, At));
        r.Revoke(Guid.NewGuid(), At.AddMinutes(1));
        Assert.Throws<DomainException>(() => new TeacherAssignment(Guid.NewGuid(), r, r.Revision, lesson, "Do it", null, false, true, null, At.AddMinutes(2)));
    }

    [Fact]
    public void QualifyingFactUsesPinnedScopeStartCutoffAndPassConditionWithInclusiveDeadline()
    {
        var r = Relation();
        var lesson = Guid.NewGuid();
        var start = At.AddMinutes(1);
        var due = At.AddMinutes(2);
        var a = new TeacherAssignment(Guid.NewGuid(), r, r.Revision, lesson, "Do it", due, true, true, null, start);
        Assert.True(a.IsQualifyingFact(r.EnrollmentId, r.CourseVersionId, lesson, start, due, true, null));
        Assert.False(a.IsQualifyingFact(r.EnrollmentId, r.CourseVersionId, lesson, At, due, true, null));
        Assert.False(a.IsQualifyingFact(r.EnrollmentId, Guid.NewGuid(), lesson, start, due, true, null));
        Assert.False(a.IsQualifyingFact(r.EnrollmentId, r.CourseVersionId, lesson, start, due, false, null));
        Assert.False(a.IsQualifyingFact(r.EnrollmentId, r.CourseVersionId, lesson, start, due, true, due));
        Assert.False(a.IsLate(due));
        Assert.True(a.IsLate(due.AddTicks(1)));
        Assert.True(a.MatchesRequest(r.Id, r.Revision, lesson, " Do it ", due, true, null));
        Assert.False(a.MatchesRequest(r.Id, r.Revision, lesson, "Different", due, true, null));
    }

    [Fact]
    public void CancelAndFeedbackAreRevisionBoundAndPreserveHistory()
    {
        var r = Relation();
        var a = new TeacherAssignment(Guid.NewGuid(), r, r.Revision, Guid.NewGuid(), "Read", null, false, false, null, At);
        var rev = a.Revision;
        Assert.Throws<DomainException>(() => a.GiveFeedback(rev, Guid.NewGuid(), "Good", false, At));
        Assert.Throws<DomainException>(() => a.Cancel(rev, Guid.NewGuid(), null, true, At));
        Assert.Equal(rev, a.Revision);
        a.Cancel(rev, Guid.NewGuid(), "Reassign", false, At.AddMinutes(1));
        Assert.False(a.IsQualifyingFact(r.EnrollmentId, r.CourseVersionId, a.LessonId, At, At.AddMinutes(2), null, null));
        Assert.Throws<DomainException>(() => a.GiveFeedback(a.Revision, Guid.NewGuid(), "Good", true, At.AddMinutes(2)));
        var next = new TeacherAssignment(Guid.NewGuid(), r, r.Revision, a.LessonId, "Retry", null, false, false, a.Id, At.AddMinutes(2));
        Assert.Equal(a.Id, next.PreviousAssignmentId);
        next.GiveFeedback(next.Revision, Guid.NewGuid(), " Good ", true, At.AddMinutes(3));
        Assert.Equal("Good", next.Feedback);
        Assert.Equal("Read", a.Instructions);
    }
}
