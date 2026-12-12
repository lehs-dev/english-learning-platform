namespace EStudy.Infrastructure.Identity;

internal sealed class TeacherPartnershipNotice
{
    private TeacherPartnershipNotice() { }

    internal TeacherPartnershipNotice(
        Guid learnerId,
        Guid applicationId,
        string kind,
        DateTimeOffset now
    )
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
