using EStudy.Domain.Common;

namespace EStudy.Domain.Identity.Profiles;

public sealed class AuditEvent
{
    private AuditEvent() { }

    public long Id { get; private set; }
    public Guid ActorId { get; private set; }
    public string ActionCode { get; private set; } = null!;
    public string TargetType { get; private set; } = null!;
    public string TargetKey { get; private set; } = null!;
    public string? OldState { get; private set; }
    public string? NewState { get; private set; }
    public string? Reason { get; private set; }
    public DateTime OccurredAt { get; private set; }

    public static AuditEvent Record(
        Guid actor,
        string action,
        string target,
        string key,
        string? reason,
        DateTime utc,
        string? before = null,
        string? after = null
    )
    {
        if (
            actor == Guid.Empty
            || string.IsNullOrWhiteSpace(action)
            || action.Length > 64
            || string.IsNullOrWhiteSpace(target)
            || target.Length > 48
            || string.IsNullOrWhiteSpace(key)
            || key.Length > 128
            || reason?.Length > 600
            || before?.Length > 80
            || after?.Length > 80
            || utc.Kind != DateTimeKind.Utc
        )
            throw new DomainException(
                "audit.invalid",
                "Invalid actor, target, action or audit details."
            );
        return new AuditEvent
        {
            ActorId = actor,
            ActionCode = action,
            TargetType = target,
            TargetKey = key,
            Reason = reason?.Trim(),
            OccurredAt = utc,
            OldState = before,
            NewState = after,
        };
    }
}
