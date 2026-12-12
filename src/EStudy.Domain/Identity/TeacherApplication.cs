using EStudy.Domain.Common;

namespace EStudy.Domain.Identity;

public sealed class TeacherApplication
{
    private TeacherApplication() { }

    private TeacherApplication(
        Guid id,
        Guid applicantLearnerId,
        Guid? previousApplicationId,
        TeacherApplicationForm form,
        Guid revision,
        DateTimeOffset submittedAt
    )
    {
        if (
            id == Guid.Empty
            || applicantLearnerId == Guid.Empty
            || revision == Guid.Empty
        )
            throw new DomainException(
                "teacher_application.invalid_identity",
                "Application, applicant and revision are required."
            );

        Id = id;
        ApplicantLearnerId = applicantLearnerId;
        PreviousApplicationId = previousApplicationId;
        Form = form
            ?? throw new DomainException(
                "teacher_application.invalid_form",
                "Application form is required."
            );
        Rev = revision;
        SubmittedAt = submittedAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid ApplicantLearnerId { get; private set; }
    public Guid? PreviousApplicationId { get; private set; }
    public TeacherApplicationForm Form { get; private set; } = null!;
    public TeacherApplicationStatus Status { get; private set; } =
        TeacherApplicationStatus.Pending;
    public Guid Rev { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecisionReason { get; private set; }

    public static TeacherApplication Submit(
        Guid id,
        Guid applicantLearnerId,
        TeacherApplicationForm form,
        Guid revision,
        DateTimeOffset now
    ) => new(id, applicantLearnerId, null, form, revision, now);

    // Authorization, latest-attempt lookup, one-pending uniqueness and replay are application/SQL concerns.
    public TeacherApplication Reapply(
        Guid applicantLearnerId,
        Guid newId,
        TeacherApplicationForm form,
        Guid revision,
        DateTimeOffset now
    )
    {
        if (applicantLearnerId != ApplicantLearnerId)
            throw new DomainException(
                "teacher_application.foreign_applicant",
                "Only the applicant can resubmit."
            );
        if (Status != TeacherApplicationStatus.Rejected)
            throw new DomainException(
                "teacher_application.invalid_state",
                "Only a rejected application can be resubmitted."
            );
        if (newId == Id || revision == Rev)
            throw new DomainException(
                "teacher_application.invalid_identity",
                "A resubmission needs a new identity and revision."
            );
        if (now < DecidedAt!.Value)
            throw new DomainException(
                "teacher_application.invalid_time",
                "Resubmission cannot precede rejection."
            );

        return new TeacherApplication(
            newId,
            ApplicantLearnerId,
            Id,
            form,
            revision,
            now
        );
    }

    // Persist approval in the same transaction as Teacher account provisioning.
    public void Approve(
        Guid actorId,
        Guid expectedRevision,
        Guid revision,
        DateTimeOffset now
    ) =>
        Decide(
            TeacherApplicationStatus.Approved,
            actorId,
            expectedRevision,
            revision,
            null,
            now
        );

    public void Reject(
        Guid actorId,
        Guid expectedRevision,
        Guid revision,
        string? reason,
        DateTimeOffset now
    ) =>
        Decide(
            TeacherApplicationStatus.Rejected,
            actorId,
            expectedRevision,
            revision,
            reason,
            now
        );

    public void RecordProvisioning(Guid expectedRevision, Guid revision)
    {
        if (
            Status != TeacherApplicationStatus.Approved
            || Rev != expectedRevision
        )
            throw new DomainException(
                "teacher_application.stale_revision",
                "The approved application revision changed."
            );
        if (revision == Guid.Empty || revision == Rev)
            throw new DomainException(
                "teacher_application.invalid_revision",
                "A new revision is required."
            );
        Rev = revision;
    }

    private void Decide(
        TeacherApplicationStatus status,
        Guid actorId,
        Guid expectedRevision,
        Guid revision,
        string? reason,
        DateTimeOffset now
    )
    {
        if (actorId == Guid.Empty)
            throw new DomainException(
                "teacher_application.invalid_identity",
                "Decision actor is required."
            );
        if (actorId == ApplicantLearnerId)
            throw new DomainException(
                "teacher_application.self_review",
                "Applicants cannot decide their own application."
            );
        if (Status != TeacherApplicationStatus.Pending)
            throw new DomainException(
                "teacher_application.invalid_state",
                "Only a pending application can be decided."
            );
        if (expectedRevision != Rev)
            throw new DomainException(
                "teacher_application.stale_revision",
                "Application revision changed."
            );
        if (revision == Guid.Empty || revision == Rev)
            throw new DomainException(
                "teacher_application.invalid_revision",
                "A new revision is required."
            );
        if (now < SubmittedAt)
            throw new DomainException(
                "teacher_application.invalid_time",
                "Decision cannot precede submission."
            );

        if (
            status == TeacherApplicationStatus.Rejected
            && string.IsNullOrWhiteSpace(reason)
        )
            throw new DomainException(
                "teacher_application.reason_required",
                "Rejection requires a reason."
            );

        Status = status;
        Rev = revision;
        DecidedBy = actorId;
        DecidedAt = now.ToUniversalTime();
        DecisionReason = reason;
    }
}
