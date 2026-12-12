namespace EStudy.Infrastructure.AcademicDemo;

internal sealed class AcademicLearnerAvatar
{
    public Guid LearnerId { get; init; }
    public Guid Revision { get; set; }
    public byte[] Content { get; set; } = [];
}
