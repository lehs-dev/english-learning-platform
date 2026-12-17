using EStudy.Domain.Common;

namespace EStudy.Domain.Identity.Profiles;

public sealed class TeacherProfile
{
    private TeacherProfile() { }

    public Guid UserId { get; private set; }
    public string Education { get; private set; } = null!;
    public string? Bio { get; private set; }
    public string State { get; private set; } = null!;
    public Guid? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public string? Reason { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static TeacherProfile Apply(
        Guid userId,
        string education,
        string? bio
    )
    {
        if (userId == Guid.Empty)
            throw new DomainException(
                "teacher.invalid_applicant",
                "An applicant is required."
            );
        var application = new TeacherProfile { UserId = userId };
        application.Submit(education, bio);
        return application;
    }

    public void Resubmit(string education, string? bio)
    {
        if (State != "Rejected")
            throw new DomainException(
                "teacher.cannot_resubmit",
                "Only a rejected application can be resubmitted."
            );
        Submit(education, bio);
    }

    private void Submit(string education, string? bio)
    {
        if (
            string.IsNullOrWhiteSpace(education)
            || education.Length > 320
            || bio?.Length > 2000
        )
            throw new DomainException(
                "teacher.invalid_education",
                "Supply education and a valid biography."
            );
        Education = education.Trim();
        Bio = bio?.Trim();
        State = "Pending";
        DecidedAt = null;
        DecidedBy = null;
        Reason = null;
    }

    public void Decide(
        Guid administrator,
        string next,
        string? reason,
        DateTime utc
    )
    {
        if (
            administrator == Guid.Empty
            || administrator == UserId
            || utc.Kind != DateTimeKind.Utc
            || utc < DecidedAt
            || (State, next)
                is not (

                    ("Pending", "Active" or "Rejected")
                    or
                    ("Active", "Suspended")
                    or
                    ("Suspended", "Active")
                )
        )
            throw new DomainException(
                "teacher.invalid_decision",
                "Invalid reviewer or teacher transition."
            );
        if (
            reason?.Length > 600
            || (
                next is "Suspended" or "Rejected"
                && string.IsNullOrWhiteSpace(reason)
            )
        )
            throw new DomainException(
                "teacher.invalid_reason",
                "Rejection and suspension require a reason."
            );
        State = next;
        DecidedAt = utc;
        DecidedBy = administrator;
        Reason = reason?.Trim();
    }
}
