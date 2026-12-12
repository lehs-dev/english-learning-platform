using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

// Assignment is not ownership and never removes historical contribution.
public sealed class TeacherCourseScope
{
    private TeacherCourseScope() { }

    public TeacherCourseScope(
        Guid teacherId,
        Guid courseId,
        Guid anchorVersionId,
        Guid actorId,
        Guid revision,
        bool authoring,
        bool guidance,
        bool analytics,
        DateTimeOffset now
    )
    {
        if (
            new[]
            {
                teacherId,
                courseId,
                anchorVersionId,
                actorId,
                revision,
            }.Any(x => x == Guid.Empty)
            || actorId == teacherId
            || !(authoring || guidance || analytics)
        )
            throw Invalid();
        TeacherId = teacherId;
        CourseId = courseId;
        AnchorVersionId = anchorVersionId;
        ChangeCore(actorId, revision, authoring, guidance, analytics, now);
    }

    public Guid TeacherId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid AnchorVersionId { get; private set; }
    public Guid ChangedBy { get; private set; }
    public Guid Revision { get; private set; }
    public bool Authoring { get; private set; }
    public bool Guidance { get; private set; }
    public bool Analytics { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }

    public void Change(
        Guid expected,
        Guid next,
        Guid actorId,
        bool authoring,
        bool guidance,
        bool analytics,
        DateTimeOffset now
    )
    {
        if (
            expected != Revision
            || next == Guid.Empty
            || next == expected
            || now < ChangedAt
        )
            throw new DomainException(
                "teachers.assignment_conflict",
                "Refresh course assignment."
            );
        if (actorId == Guid.Empty || actorId == TeacherId)
            throw Invalid();
        ChangeCore(actorId, next, authoring, guidance, analytics, now);
    }

    private void ChangeCore(
        Guid actorId,
        Guid revision,
        bool authoring,
        bool guidance,
        bool analytics,
        DateTimeOffset now
    )
    {
        ChangedBy = actorId;
        Revision = revision;
        Authoring = authoring;
        Guidance = guidance;
        Analytics = analytics;
        ChangedAt = now.ToUniversalTime();
    }

    private static DomainException Invalid() =>
        new(
            "teachers.invalid_assignment",
            "Explicit teacher, course and assignment scope required."
        );
}
