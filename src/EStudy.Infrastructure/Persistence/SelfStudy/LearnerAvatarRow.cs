namespace EStudy.Infrastructure.Persistence.SelfStudy;

internal sealed class LearnerAvatarRow
{
    public Guid LearnerId { get; init; }
    public Guid Revision { get; set; }
    public byte[] Content { get; set; } = [];
}
