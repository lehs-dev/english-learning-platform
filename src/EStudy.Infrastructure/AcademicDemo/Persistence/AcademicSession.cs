namespace EStudy.Infrastructure.AcademicDemo;

internal sealed class AcademicSession
{
    public Guid Id { get; set; }
    public Guid LearnerId { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string Payload { get; set; } = "";
}
