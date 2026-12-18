using EStudy.Domain.Common;

namespace EStudy.Domain.Classroom;

public sealed class ClassEnrollment
{
    private ClassEnrollment() { }

    public long ClassId { get; private set; }
    public Guid LearnerId { get; private set; }
    public string State { get; private set; } = null!;
    public DateTime JoinedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    internal static ClassEnrollment New(long classId, Guid learner) =>
        new()
        {
            ClassId = classId,
            LearnerId = learner,
            State = "Left",
        };

    internal void Join(DateTime utc)
    {
        if (State != "Left" || utc.Kind != DateTimeKind.Utc || utc < EndedAt)
            throw new DomainException(
                "class.join_conflict",
                "An existing or removed enrollment cannot be joined again."
            );
        JoinedAt = utc;
        EndedAt = null;
        State = "Active";
    }

    public void Leave(DateTime utc) => End("Left", utc);

    public void Remove(DateTime utc) => End("Removed", utc);

    public void AllowRejoin()
    {
        if (State != "Removed")
            throw new DomainException(
                "class.not_removed",
                "Only removed learners need permission to rejoin."
            );
        State = "Left";
    }

    private void End(string state, DateTime utc)
    {
        if (State != "Active" || utc.Kind != DateTimeKind.Utc || utc < JoinedAt)
            throw new DomainException(
                "class.not_enrolled",
                "The learner is not currently enrolled."
            );
        State = state;
        EndedAt = utc;
    }
}
