namespace EStudy.Infrastructure.Persistence;

internal sealed class TeacherAssignmentFact
{
    public Guid AssignmentId { get; init; }
    public Guid SessionId { get; init; }
    public DateTimeOffset CompletedAt { get; init; }
}
