using EStudy.Domain.Common;

namespace EStudy.Domain.Classroom;

public sealed class ClassReview
{
    private ClassReview() { }

    public long Id { get; private set; }
    public long ClassId { get; private set; }
    public Guid TeacherId { get; private set; }
    public int RoundNo { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public string Outcome { get; private set; } = null!;
    public Guid? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public string? Reason { get; private set; }
    public bool IsCurrent { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    internal static ClassReview Pending(
        long classId,
        Guid teacherId,
        int round,
        DateTime utc
    ) =>
        new()
        {
            ClassId = classId,
            TeacherId = teacherId,
            RoundNo = round,
            SubmittedAt = utc,
            Outcome = "Pending",
            IsCurrent = true,
        };

    internal void Supersede()
    {
        if (!IsCurrent || Outcome != "Returned")
            throw new DomainException(
                "class.review_closed",
                "Only the current returned decision can be superseded."
            );
        IsCurrent = false;
    }

    internal void Decide(
        Guid reviewer,
        bool approve,
        string? reason,
        DateTime utc
    )
    {
        if (reviewer == Guid.Empty || reviewer == TeacherId)
            throw new DomainException(
                "class.self_review",
                "The reviewer must be independent of the owner."
            );
        if (
            !IsCurrent
            || Outcome != "Pending"
            || utc.Kind != DateTimeKind.Utc
            || utc < SubmittedAt
        )
            throw new DomainException(
                "class.review_closed",
                "Review must be pending and current."
            );
        if (
            (!approve && string.IsNullOrWhiteSpace(reason))
            || reason?.Trim().Length > 800
        )
            throw new DomainException(
                "class.invalid_reason",
                "Provide a reason of up to 800 characters for a return."
            );
        Outcome = approve ? "Approved" : "Returned";
        DecidedBy = reviewer;
        DecidedAt = utc;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }
}
