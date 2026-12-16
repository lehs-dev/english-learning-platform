namespace EStudy.Infrastructure.Persistence.SelfStudy;

internal sealed class SelfStudySessionRow
{
    public Guid Id { get; set; }
    public Guid LearnerId { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string Payload { get; set; } = "";
}
