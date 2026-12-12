namespace EStudy.Infrastructure.Identity;

internal sealed class TeacherDecisionReceipt
{
    private TeacherDecisionReceipt() { }

    internal TeacherDecisionReceipt(
        Guid applicationId,
        Guid requestId,
        Guid expectedRevision,
        Guid revision,
        Guid actorId,
        Guid? teacherId
    )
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
