namespace EStudy.Infrastructure.Identity;

internal sealed class TeacherDecisionReceipt
{
    private TeacherDecisionReceipt() { }
    internal TeacherDecisionReceipt(Guid applicationId, Guid requestId, Guid expectedRevision, Guid revision, Guid actorId, Guid? teacherId)
    {
        ApplicationId = applicationId;
        RequestId = requestId;
        ExpectedRevision = expectedRevision;
        Revision = revision;
        ActorId = actorId;
        TeacherId = teacherId;
    }
    public Guid ApplicationId { get; private set; }
    public Guid RequestId { get; private set; }
    public Guid ExpectedRevision { get; private set; }
    public Guid Revision { get; private set; }
    public Guid ActorId { get; private set; }
    public Guid? TeacherId { get; private set; }
}

internal sealed class TeacherActivationGrant
{
    private TeacherActivationGrant() { }
    internal TeacherActivationGrant(Guid id, Guid learnerId, Guid teacherId, Guid issuedBy, DateTimeOffset now, string? reason)
    {
        Id = id;
        LearnerId = learnerId;
        TeacherId = teacherId;
        IssuedBy = issuedBy;
        IssuedAt = now;
        ExpiresAt = now.AddHours(72);
        Reason = reason;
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
    internal bool Available(DateTimeOffset now) => ConsumedAt is null && RevokedAt is null && now >= IssuedAt && now < ExpiresAt;
    internal void Consume(Guid requestId, DateTimeOffset now)
    {
        if (!Available(now) || requestId == Guid.Empty)
            throw new InvalidOperationException("Activation grant is not available.");
        ConsumedAt = now;
        ConsumedRequestId = requestId;
    }
    internal void Revoke(DateTimeOffset now)
    {
        if (ConsumedAt is not null || RevokedAt is not null)
            throw new InvalidOperationException("Activation grant is terminal.");
        RevokedAt = now;
    }
}

internal sealed class TeacherPartnershipNotice
{
    private TeacherPartnershipNotice() { }
    internal TeacherPartnershipNotice(Guid learnerId, Guid applicationId, string kind, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        LearnerId = learnerId;
        ApplicationId = applicationId;
        Kind = kind;
        OccurredAt = now;
    }
    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public string Kind { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }
}
