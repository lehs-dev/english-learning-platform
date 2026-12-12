namespace EStudy.Infrastructure.Persistence;

internal sealed class TeacherProfileAvatar
{
    public Guid Id { get; init; }
    public byte[] Content { get; init; } = [];
}
