namespace EStudy.Infrastructure.Persistence;

internal sealed class ReportMutationReceipt
{
    private ReportMutationReceipt() { }

    internal ReportMutationReceipt(
        Guid actorId,
        Guid key,
        Guid reportId,
        string hash,
        Guid revision,
        DateTimeOffset now
    )
    {
        ActorId = actorId;
        RequestKey = key;
        ReportId = reportId;
        PayloadHash = hash;
        Revision = revision;
        CreatedAt = now;
    }

    public Guid ActorId { get; private set; }
    public Guid RequestKey { get; private set; }
    public Guid ReportId { get; private set; }
    public string PayloadHash { get; private set; } = null!;
    public Guid Revision { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
