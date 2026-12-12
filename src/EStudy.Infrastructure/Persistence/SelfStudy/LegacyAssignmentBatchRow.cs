namespace EStudy.Infrastructure.Persistence.SelfStudy;

internal sealed class LegacyAssignmentBatchRow
{
    public Guid Id { get; init; }
    public Guid TeacherId { get; init; }
    public string Fingerprint { get; init; } = "";
}
