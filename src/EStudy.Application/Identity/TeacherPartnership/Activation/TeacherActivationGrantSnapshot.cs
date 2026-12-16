namespace EStudy.Application.Identity.TeacherPartnership;

public sealed record TeacherActivationGrantSnapshot(
    Guid Id,
    Guid LearnerId,
    Guid TeacherId,
    Guid IssuedBy,
    DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? ConsumedAt,
    Guid? ConsumedRequestId,
    DateTimeOffset? RevokedAt,
    string? Reason
)
{
    public static TeacherActivationGrantSnapshot Create(
        Guid id,
        Guid learnerId,
        Guid teacherId,
        Guid actorId,
        DateTimeOffset now,
        string? reason
    ) =>
        new(
            id,
            learnerId,
            teacherId,
            actorId,
            now,
            TeacherActivationPolicy.Expiry(now),
            null,
            null,
            null,
            reason
        );
}
