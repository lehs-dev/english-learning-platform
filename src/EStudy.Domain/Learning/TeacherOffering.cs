using EStudy.Domain.Common;

namespace EStudy.Domain.Learning;

public sealed class TeacherOffering
{
    private TeacherOffering() { }

    public TeacherOffering(
        Guid id,
        Guid teacherId,
        Guid courseId,
        Guid revision,
        int? capacity,
        bool open,
        DateTimeOffset now
    )
    {
        if (
            new[] { id, teacherId, courseId, revision }.Any(x =>
                x == Guid.Empty
            )
        )
            throw Invalid();
        Id = id;
        TeacherId = teacherId;
        CourseId = courseId;
        Revision = revision;
        Capacity = ValidateCapacity(capacity);
        IsOpen = open;
        CreatedAt = now.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid TeacherId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid Revision { get; private set; }
    public int? Capacity { get; private set; }
    public bool IsOpen { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public void Change(Guid expected, Guid next, int? capacity, bool open)
    {
        if (expected != Revision || next == Guid.Empty || next == expected)
            throw new DomainException(
                "guided.stale_offering",
                "Refresh offering before changing."
            );
        Capacity = ValidateCapacity(capacity);
        IsOpen = open;
        Revision = next;
    }

    public bool HasSeat(int active) =>
        active >= 0 && (Capacity is null || active < Capacity);

    private static int? ValidateCapacity(int? capacity) =>
        capacity is <= 0 ? throw Invalid() : capacity;

    private static DomainException Invalid() =>
        new(
            "guided.invalid_offering",
            "Identifiers and positive capacity required."
        );
}
