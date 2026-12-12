using EStudy.Domain.Common;

namespace EStudy.Domain.Learning;

public sealed class TeacherAssignment
{
    private TeacherAssignment() { }

    public TeacherAssignment(
        Guid id,
        LearningRelationship relationship,
        Guid expectedRelationshipRevision,
        Guid lessonId,
        string? instructions,
        DateTimeOffset? dueAt,
        bool requirePass,
        bool scored,
        Guid? previousAssignmentId,
        DateTimeOffset now
    )
    {
        if (
            id == Guid.Empty
            || lessonId == Guid.Empty
            || previousAssignmentId == id
            || previousAssignmentId == Guid.Empty
            || now < relationship.ActivatedAt
        )
            throw Invalid();
        if (
            relationship.EndedAt.HasValue
            || relationship.Revision != expectedRelationshipRevision
        )
            throw Conflict();
        var text = instructions?.Trim() ?? "";
        if (text.Length is < 1 or > 2000 || requirePass && !scored)
            throw Invalid();
        Id = id;
        RelationshipId = relationship.Id;
        EnrollmentId = relationship.EnrollmentId;
        CourseVersionId = relationship.CourseVersionId;
        LessonId = lessonId;
        RelationshipRevisionAtAssignment = expectedRelationshipRevision;
        Instructions = text;
        DueAt = dueAt?.ToUniversalTime();
        RequirePass = requirePass;
        PreviousAssignmentId = previousAssignmentId;
        AssignedAt = now.ToUniversalTime();
        Revision = id;
    }

    public Guid Id { get; private set; }
    public Guid RelationshipId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public Guid LessonId { get; private set; }
    public Guid RelationshipRevisionAtAssignment { get; private set; }
    public Guid? PreviousAssignmentId { get; private set; }
    public string Instructions { get; private set; } = null!;
    public DateTimeOffset AssignedAt { get; private set; }
    public DateTimeOffset? DueAt { get; private set; }
    public bool RequirePass { get; private set; }
    public Guid Revision { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancelReason { get; private set; }
    public string? Feedback { get; private set; }
    public DateTimeOffset? FeedbackAt { get; private set; }

    public bool MatchesRequest(
        Guid relationshipId,
        Guid relationshipRevision,
        Guid lessonId,
        string? instructions,
        DateTimeOffset? dueAt,
        bool requirePass,
        Guid? previous
    ) =>
        RelationshipId == relationshipId
        && RelationshipRevisionAtAssignment == relationshipRevision
        && LessonId == lessonId
        && Instructions == instructions?.Trim()
        && DueAt == dueAt
        && RequirePass == requirePass
        && PreviousAssignmentId == previous;

    public bool IsQualifyingFact(
        Guid enrollmentId,
        Guid versionId,
        Guid lessonId,
        DateTimeOffset startedAt,
        DateTimeOffset completedAt,
        bool? passed,
        DateTimeOffset? relationshipEndedAt
    ) =>
        enrollmentId == EnrollmentId
        && versionId == CourseVersionId
        && lessonId == LessonId
        && startedAt >= AssignedAt
        && completedAt >= startedAt
        && (!relationshipEndedAt.HasValue || completedAt < relationshipEndedAt)
        && (!CancelledAt.HasValue || completedAt < CancelledAt)
        && (!RequirePass || passed == true);

    public bool IsLate(DateTimeOffset completedAt) =>
        DueAt.HasValue && completedAt > DueAt.Value;

    public void Cancel(
        Guid expectedRevision,
        Guid nextRevision,
        string? reason,
        bool completed,
        DateTimeOffset now
    )
    {
        RequireChange(expectedRevision, nextRevision, now);
        var text = reason?.Trim();
        if (completed || FeedbackAt.HasValue || text?.Length > 500)
            throw Conflict();
        CancelledAt = now.ToUniversalTime();
        CancelReason = string.IsNullOrEmpty(text) ? null : text;
        Revision = nextRevision;
    }

    public void GiveFeedback(
        Guid expectedRevision,
        Guid nextRevision,
        string? feedback,
        bool completed,
        DateTimeOffset now
    )
    {
        RequireChange(expectedRevision, nextRevision, now);
        var text = feedback?.Trim() ?? "";
        if (!completed)
            throw Conflict();
        if (text.Length is < 1 or > 1000)
            throw Invalid();
        Feedback = text;
        FeedbackAt = now.ToUniversalTime();
        Revision = nextRevision;
    }

    private void RequireChange(Guid expected, Guid next, DateTimeOffset now)
    {
        if (
            CancelledAt.HasValue
            || expected != Revision
            || next == Guid.Empty
            || next == Revision
            || now < AssignedAt
        )
            throw Conflict();
    }

    private static DomainException Invalid() =>
        new(
            "guided.invalid_assignment",
            "Valid lesson, instructions and completion condition required."
        );

    private static DomainException Conflict() =>
        new(
            "guided.assignment_conflict",
            "Assignment or relationship changed. Refresh and retry."
        );
}
