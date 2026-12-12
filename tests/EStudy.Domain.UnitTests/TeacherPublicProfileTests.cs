using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Domain.UnitTests;

public sealed class TeacherPublicProfileTests
{
    private static TeacherPublicProfile Draft()
    {
        var profile = new TeacherPublicProfile(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        profile.Edit(profile.Revision, Guid.NewGuid(), "Teacher", "Introduction", "Speaking", "Five years", ["A1", "B1"]);
        return profile;
    }

    [Fact]
    public void PendingCannotBeEditedAndRejectedUpdatePreservesApprovedSnapshot()
    {
        var p = Draft();
        var now = DateTimeOffset.UnixEpoch;
        var reviewer = Guid.NewGuid();
        p.Submit(p.Revision, Guid.NewGuid(), now);
        Assert.Throws<DomainException>(() => p.Edit(p.Revision, Guid.NewGuid(), "Invalid", "x", "x", "x", ["A1"]));
        Assert.Throws<DomainException>(() => p.Decide(p.Revision, Guid.NewGuid(), p.TeacherId, TeacherProfileStatus.Approved, "self", 2, now));
        var snapshot = p.Decide(p.Revision, Guid.NewGuid(), reviewer, TeacherProfileStatus.Approved, "Checked", 2, now);
        Assert.Equal(snapshot.Id, p.ApprovedSnapshotId);
        Assert.Equal(2L, p.VisibleEpoch);
        p.Edit(p.Revision, Guid.NewGuid(), "New name", "New intro", "Grammar", "New experience", ["C1"]);
        p.Submit(p.Revision, Guid.NewGuid(), now);
        var reject = p.Decide(p.Revision, Guid.NewGuid(), reviewer, TeacherProfileStatus.Rejected, "Not approved", 2, now);
        Assert.Equal("New name", reject.DisplayName);
        Assert.Equal("Teacher", snapshot.DisplayName);
        Assert.Equal(snapshot.Id, p.ApprovedSnapshotId);
        p.Hide(p.Revision, Guid.NewGuid());
        Assert.Null(p.VisibleEpoch);
        Assert.Equal(snapshot.Id, p.ApprovedSnapshotId);
    }

    [Fact]
    public void HideWithdrawsPendingSubmissionAndRejectsStaleApproval()
    {
        var p = Draft();
        var now = DateTimeOffset.UnixEpoch;
        p.Submit(p.Revision, Guid.NewGuid(), now);
        var pending = p.Revision;
        p.Hide(pending, Guid.NewGuid());
        Assert.Equal(TeacherProfileStatus.Draft, p.Status);
        Assert.Null(p.VisibleEpoch);
        Assert.Throws<DomainException>(() => p.Decide(pending, Guid.NewGuid(), Guid.NewGuid(),
            TeacherProfileStatus.Approved, "Late review", 1, now));
    }

    [Fact]
    public void InvalidInputAndStaleRevisionDoNotChangeDraft()
    {
        var p = Draft();
        var revision = p.Revision;
        Assert.Throws<DomainException>(() => p.Edit(revision, Guid.NewGuid(), "Name", "Intro", "Speaking", "Experience", ["a1"]));
        Assert.Throws<DomainException>(() => p.Submit(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        Assert.Equal(revision, p.Revision);
        Assert.Equal("Teacher", p.DisplayName);
        Assert.Equal("|A1|B1|", p.Levels);
    }
}
