using EStudy.Application.Identity.TeacherPartnership;

namespace EStudy.Infrastructure.Identity;

internal sealed class TeacherActivationGrant
{
    private TeacherActivationGrant() { }

    internal TeacherActivationGrant(TeacherActivationGrantSnapshot state)
    {
        Id = state.Id;
        LearnerId = state.LearnerId;
        TeacherId = state.TeacherId;
        IssuedBy = state.IssuedBy;
        IssuedAt = state.IssuedAt;
        ExpiresAt = state.ExpiresAt;
        ConsumedAt = state.ConsumedAt;
        ConsumedRequestId = state.ConsumedRequestId;
        RevokedAt = state.RevokedAt;
        Reason = state.Reason;
    }

    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public Guid TeacherId { get; private set; }
    public Guid IssuedBy { get; private set; }
    public DateTimeOffset IssuedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? ConsumedAt { get; private set; }
    public Guid? ConsumedRequestId { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public string? Reason { get; private set; }

    internal bool Available(DateTimeOffset now) =>
        ConsumedAt is null
        && RevokedAt is null
        && now >= IssuedAt
        && now < ExpiresAt;

    internal void Consume(Guid requestId, DateTimeOffset now)
    {
        if (!Available(now) || requestId == Guid.Empty)
            throw new InvalidOperationException(
                "Activation grant is not available."
            );
        ConsumedAt = now;
        ConsumedRequestId = requestId;
    }

    internal void Revoke(DateTimeOffset now)
    {
        if (ConsumedAt is not null || RevokedAt is not null)
            throw new InvalidOperationException(
                "Activation grant is terminal."
            );
        RevokedAt = now;
    }
}
