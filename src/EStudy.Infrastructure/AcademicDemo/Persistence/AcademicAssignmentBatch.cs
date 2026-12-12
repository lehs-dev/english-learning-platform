namespace EStudy.Infrastructure.AcademicDemo;

internal sealed class AcademicAssignmentBatch
{
    public Guid Id { get; init; }
    public Guid TeacherId { get; init; }
    public string Fingerprint { get; init; } = "";
}
