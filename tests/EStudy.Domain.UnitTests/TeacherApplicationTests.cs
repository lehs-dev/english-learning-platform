using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Domain.UnitTests;

public sealed class TeacherApplicationTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;
    private static TeacherApplicationForm Form(string bio = "Original") =>
        new("Applicant", bio, "Experience", "Motivation", "Qualification");

    private static TeacherApplication Submit() =>
        TeacherApplication.Submit(Guid.NewGuid(), Guid.NewGuid(), Form(), Guid.NewGuid(), Now);

    [Fact]
    public void Submission_preserves_five_fields_and_starts_pending()
    {
        var application = Submit();
        Assert.Equal(TeacherApplicationStatus.Pending, application.Status);
        Assert.Null(application.PreviousApplicationId);
        Assert.Null(application.DecidedBy);
        Assert.Null(application.DecidedAt);
        Assert.Equal("Applicant", application.Form.FullName);
        Assert.Equal("Original", application.Form.Bio);
        Assert.Equal("Experience", application.Form.TeachingExperience);
        Assert.Equal("Motivation", application.Form.Motivation);
        Assert.Equal("Qualification", application.Form.QualificationSummary);
    }

    [Fact]
    public void Reapply_creates_new_pending_snapshot_without_overwriting_rejected_evidence()
    {
        var original = Submit();
        var admin = Guid.NewGuid();
        var rejectedRevision = Guid.NewGuid();
        original.Reject(admin, original.Rev, rejectedRevision, "Review feedback", Now.AddMinutes(1));

        var nextId = Guid.NewGuid();
        var nextRev = Guid.NewGuid();
        var next = original.Reapply(original.ApplicantLearnerId, nextId, Form("Edited"), nextRev, Now.AddMinutes(2));

        Assert.Equal(nextId, next.Id);
        Assert.Equal(nextRev, next.Rev);
        Assert.Equal(original.Id, next.PreviousApplicationId);
        Assert.Equal(original.ApplicantLearnerId, next.ApplicantLearnerId);
        Assert.Equal(TeacherApplicationStatus.Pending, next.Status);
        Assert.Null(next.DecidedBy);
        Assert.Null(next.DecisionReason);
        Assert.Equal("Edited", next.Form.Bio);
        Assert.Equal(TeacherApplicationStatus.Rejected, original.Status);
        Assert.Equal("Original", original.Form.Bio);
        Assert.Equal("Review feedback", original.DecisionReason);
        Assert.Equal(admin, original.DecidedBy);
        Assert.Equal(rejectedRevision, original.Rev);
    }

    [Fact]
    public void Pending_and_approved_applications_cannot_be_resubmitted()
    {
        var application = Submit();
        Assert.Throws<DomainException>(() => application.Reapply(application.ApplicantLearnerId,
            Guid.NewGuid(), Form(), Guid.NewGuid(), Now));
        application.Approve(Guid.NewGuid(), application.Rev, Guid.NewGuid(), Now);
        Assert.Throws<DomainException>(() => application.Reapply(application.ApplicantLearnerId,
            Guid.NewGuid(), Form(), Guid.NewGuid(), Now));
    }

    [Fact]
    public void Foreign_applicant_cannot_reapply_even_after_rejection()
    {
        var application = Submit();
        application.Reject(Guid.NewGuid(), application.Rev, Guid.NewGuid(), "Reason", Now);
        var revision = application.Rev;
        var error = Assert.Throws<DomainException>(() => application.Reapply(Guid.NewGuid(),
            Guid.NewGuid(), Form(), Guid.NewGuid(), Now));
        Assert.Equal("teacher_application.foreign_applicant", error.Code);
        Assert.Equal(revision, application.Rev);
        Assert.Equal(TeacherApplicationStatus.Rejected, application.Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Self_decision_is_denied_without_mutation(bool approve)
    {
        var application = Submit();
        var revision = application.Rev;
        var error = Assert.Throws<DomainException>(() =>
        {
            if (approve)
                application.Approve(application.ApplicantLearnerId, revision, Guid.NewGuid(), Now);
            else
                application.Reject(application.ApplicantLearnerId, revision, Guid.NewGuid(), "Reason", Now);
        });
        Assert.Equal("teacher_application.self_review", error.Code);
        AssertPendingUnchanged(application, revision);
    }

    [Fact]
    public void Stale_revision_cannot_decide_pending_application()
    {
        var application = Submit();
        var revision = application.Rev;
        var error = Assert.Throws<DomainException>(() =>
            application.Approve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now));
        Assert.Equal("teacher_application.stale_revision", error.Code);
        AssertPendingUnchanged(application, revision);
    }

    [Fact]
    public void Approval_records_decision_once_and_terminal_state_cannot_be_overwritten()
    {
        var application = Submit();
        var originalRevision = application.Rev;
        var admin = Guid.NewGuid();
        var revision = Guid.NewGuid();
        var decidedAt = Now.AddMinutes(1);
        application.Approve(admin, originalRevision, revision, decidedAt);
        Assert.Throws<DomainException>(() => application.Approve(admin, originalRevision, Guid.NewGuid(), decidedAt));
        Assert.Throws<DomainException>(() => application.Reject(Guid.NewGuid(), revision, Guid.NewGuid(), "Reason", decidedAt));
        Assert.Equal(TeacherApplicationStatus.Approved, application.Status);
        Assert.Equal(admin, application.DecidedBy);
        Assert.Equal(decidedAt, application.DecidedAt);
        Assert.Equal(revision, application.Rev);
        Assert.Null(application.DecisionReason);
    }

    [Fact]
    public void Rejected_evidence_cannot_be_approved_or_rejected_again()
    {
        var application = Submit();
        application.Reject(Guid.NewGuid(), application.Rev, Guid.NewGuid(), "Original reason", Now);
        var revision = application.Rev;
        Assert.Throws<DomainException>(() => application.Approve(Guid.NewGuid(), revision, Guid.NewGuid(), Now));
        Assert.Throws<DomainException>(() => application.Reject(Guid.NewGuid(), revision, Guid.NewGuid(), "New reason", Now));
        Assert.Equal("Original reason", application.DecisionReason);
        Assert.Equal(revision, application.Rev);
    }

    [Fact]
    public void Invalid_identity_revision_and_time_do_not_change_state()
    {
        var application = Submit();
        var revision = application.Rev;
        Assert.Throws<DomainException>(() => application.Approve(Guid.Empty, revision, Guid.NewGuid(), Now));
        Assert.Throws<DomainException>(() => application.Approve(Guid.NewGuid(), revision, revision, Now));
        Assert.Throws<DomainException>(() => application.Approve(Guid.NewGuid(), revision, Guid.Empty, Now));
        Assert.Throws<DomainException>(() => application.Approve(Guid.NewGuid(), revision, Guid.NewGuid(), Now.AddSeconds(-1)));
        AssertPendingUnchanged(application, revision);
    }

    [Fact]
    public void Reapply_requires_new_identity_revision_and_time_after_decision()
    {
        var application = Submit();
        application.Reject(Guid.NewGuid(), application.Rev, Guid.NewGuid(), "Reason", Now.AddMinutes(1));
        Assert.Throws<DomainException>(() => application.Reapply(application.ApplicantLearnerId,
            application.Id, Form(), Guid.NewGuid(), Now.AddMinutes(2)));
        Assert.Throws<DomainException>(() => application.Reapply(application.ApplicantLearnerId,
            Guid.NewGuid(), Form(), application.Rev, Now.AddMinutes(2)));
        Assert.Throws<DomainException>(() => application.Reapply(application.ApplicantLearnerId,
            Guid.NewGuid(), Form(), Guid.NewGuid(), Now));
        Assert.Equal(TeacherApplicationStatus.Rejected, application.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Every_form_field_is_required(string? invalid)
    {
        Assert.Throws<DomainException>(() => new TeacherApplicationForm(invalid, "B", "E", "M", "Q"));
        Assert.Throws<DomainException>(() => new TeacherApplicationForm("N", invalid, "E", "M", "Q"));
        Assert.Throws<DomainException>(() => new TeacherApplicationForm("N", "B", invalid, "M", "Q"));
        Assert.Throws<DomainException>(() => new TeacherApplicationForm("N", "B", "E", invalid, "Q"));
        Assert.Throws<DomainException>(() => new TeacherApplicationForm("N", "B", "E", "M", invalid));
    }

    [Fact]
    public void Form_length_limits_allow_exact_boundary_and_reject_overflow()
    {
        var name = new string('n', 160);
        var detail = new string('d', 2000);
        var form = new TeacherApplicationForm(name, detail, detail, detail, detail);
        Assert.Equal(name, form.FullName);
        Assert.Equal(detail, form.QualificationSummary);
        Assert.Throws<DomainException>(() => new TeacherApplicationForm(name + "x", detail, detail, detail, detail));
        Assert.Throws<DomainException>(() => new TeacherApplicationForm(name, detail + "x", detail, detail, detail));
        Assert.Throws<DomainException>(() => new TeacherApplicationForm(name, detail, detail + "x", detail, detail));
        Assert.Throws<DomainException>(() => new TeacherApplicationForm(name, detail, detail, detail + "x", detail));
        Assert.Throws<DomainException>(() => new TeacherApplicationForm(name, detail, detail, detail, detail + "x"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Reject_requires_nonblank_reason_without_mutating_pending(string? reason)
    {
        var application = Submit();
        var revision = application.Rev;
        var error = Assert.Throws<DomainException>(() =>
            application.Reject(Guid.NewGuid(), revision, Guid.NewGuid(), reason, Now));
        Assert.Equal("teacher_application.reason_required", error.Code);
        AssertPendingUnchanged(application, revision);
    }

    private static void AssertPendingUnchanged(TeacherApplication application, Guid revision)
    {
        Assert.Equal(TeacherApplicationStatus.Pending, application.Status);
        Assert.Equal(revision, application.Rev);
        Assert.Null(application.DecidedBy);
        Assert.Null(application.DecidedAt);
        Assert.Null(application.DecisionReason);
    }
}
