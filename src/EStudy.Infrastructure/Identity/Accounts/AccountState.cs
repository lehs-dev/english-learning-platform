using EStudy.Application.Common;

namespace EStudy.Infrastructure.Identity;

// Identity persistence metadata. Account kind is never accepted from public registration.
public sealed class AccountState
{
    private AccountState() { }

    internal static AccountState NewLearner(
        Guid userId,
        string? displayName,
        DateTimeOffset now,
        string? handle = null
    ) =>
        new()
        {
            UserId = userId,
            DisplayName = displayName,
            Handle = handle,
            PublicCode = PublicCodeFor(userId),
            AccountKind = "Learner",
            ActivationState = "Active",
            ActivatedAt = now,
            UpdatedAt = now,
            Rev = Guid.NewGuid(),
        };

    private static string PublicCodeFor(Guid userId) =>
        (
            (ulong)BitConverter.ToInt64(userId.ToByteArray(), 0) & long.MaxValue
        ).ToString("D8");

    internal static AccountState NewAcademicStaff(
        Guid userId,
        string displayName,
        string kind,
        DateTimeOffset now
    )
    {
        if (kind is not ("Admin" or "Teacher"))
            throw new ArgumentOutOfRangeException(nameof(kind));
        var state = NewLearner(userId, displayName, now);
        state.AccountKind = kind;
        return state;
    }

    internal static AccountState NewTeacher(Guid userId, DateTimeOffset now) =>
        new()
        {
            UserId = userId,
            PublicCode = PublicCodeFor(userId),
            AccountKind = "Teacher",
            ActivationState = "PendingActivation",
            UpdatedAt = now,
            Rev = Guid.NewGuid(),
        };

    internal void ActivateTeacher(DateTimeOffset now)
    {
        if (
            AccountKind != "Teacher"
            || ActivationState != "PendingActivation"
            || IsSuspended
        )
            throw new UseCaseException(
                409,
                "identity.activation_conflict",
                "Teacher cannot be activated."
            );
        ActivationState = "Active";
        ActivatedAt = now;
        UpdatedAt = now;
        Rev = Guid.NewGuid();
    }

    internal void RenewTeacherActivation(DateTimeOffset now)
    {
        if (
            AccountKind != "Teacher"
            || ActivationState != "PendingActivation"
            || IsSuspended
        )
            throw new UseCaseException(
                409,
                "identity.activation_conflict",
                "Teacher cannot be reissued."
            );
        UpdatedAt = now;
        Rev = Guid.NewGuid();
    }

    internal void ChangeSuspension(
        Guid actorId,
        Guid expectedRevision,
        bool suspend,
        string reason,
        DateTimeOffset now
    )
    {
        EStudy.Application.Identity.Administration.AccountSuspensionPolicy.Validate(
            actorId,
            UserId,
            Rev,
            expectedRevision,
            IsSuspended,
            suspend,
            reason
        );
        reason = reason?.Trim() ?? string.Empty;

        IsSuspended = suspend;
        SuspendedAt = suspend ? now : null;
        SuspendedBy = suspend ? actorId : null;
        Reason = suspend ? reason : null;
        UpdatedAt = now;
        Rev = Guid.NewGuid();
    }

    internal void ChangeAcademicDisplayName(string name, DateTimeOffset now)
    {
        DisplayName = name;
        RecordAcademicAccountChange(now);
    }

    internal void RecordAcademicAccountChange(DateTimeOffset now)
    {
        UpdatedAt = now;
        Rev = Guid.NewGuid();
    }

    public Guid UserId { get; private set; }
    public string? DisplayName { get; private set; }
    public string? Handle { get; private set; }
    public string PublicCode { get; private set; } = null!;
    public string AccountKind { get; private set; } = null!;
    public string ActivationState { get; private set; } = null!;
    public DateTimeOffset? ActivatedAt { get; private set; }
    public bool IsSuspended { get; private set; }
    public DateTimeOffset? SuspendedAt { get; private set; }
    public Guid? SuspendedBy { get; private set; }
    public string? Reason { get; private set; }
    public Guid Rev { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
}
