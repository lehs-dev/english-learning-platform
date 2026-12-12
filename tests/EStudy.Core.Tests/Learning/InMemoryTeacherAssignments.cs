using EStudy.Application.Learning;
using EStudy.Domain.Learning;

namespace EStudy.Core.Tests.Learning;

internal sealed class InMemoryTeacherAssignments(
    TeacherGuidanceTestContext context,
    LearningRelationship relationship
) : ITeacherAssignmentStore
{
    internal LearningRelationship Relationship { get; } = relationship;
    internal TeacherAssignment? Stored { get; set; }
    internal TeacherAssignment? Predecessor { get; set; }
    internal bool ActiveAfterLock { get; set; } = true;
    internal bool Completed { get; set; }
    internal bool Scored { get; set; } = true;
    internal int Adds { get; private set; }

    public Task<LearningRelationship?> FindRelationshipAsync(
        Guid relationshipId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    )
    {
        context.Events.Add("relationship");
        return Task.FromResult<LearningRelationship?>(Relationship);
    }

    public Task<Guid> ReadCourseIdAsync(Guid versionId, CancellationToken ct) =>
        Task.FromResult(TeacherGuidanceTestContext.CourseId);

    public Task<bool> IsActiveRelationshipAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    )
    {
        context.Events.Add("active-recheck");
        return Task.FromResult(ActiveAfterLock);
    }

    public Task<GuidedPage<AssignmentView>> ReadPageAsync(
        LearningRelationship relationship,
        int page,
        bool teacher,
        CancellationToken ct
    ) => Task.FromResult(new GuidedPage<AssignmentView>([], 0, page, 20));

    public Task<TeacherAssignment?> FindPredecessorAsync(
        Guid assignmentId,
        Guid relationshipId,
        Guid lessonId,
        CancellationToken ct
    )
    {
        context.Events.Add("predecessor");
        return Task.FromResult(Predecessor);
    }

    public Task<TeacherAssignment?> FindReplayAsync(
        Guid requestId,
        CancellationToken ct
    )
    {
        context.Events.Add("assignment-replay");
        return Task.FromResult(Stored?.Id == requestId ? Stored : null);
    }

    public Task<bool> ExistsAsync(
        Guid relationshipId,
        Guid lessonId,
        Guid? previousAssignmentId,
        CancellationToken ct
    ) => Task.FromResult(false);

    public Task<bool> LessonExistsAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    ) => Task.FromResult(true);

    public Task<bool> LessonHasExerciseAsync(
        Guid lessonId,
        CancellationToken ct
    ) => Task.FromResult(Scored);

    public void Add(TeacherAssignment assignment)
    {
        Adds++;
        Stored = assignment;
    }

    public Task<TeacherAssignment?> FindOwnedAsync(
        Guid assignmentId,
        Guid relationshipId,
        CancellationToken ct
    ) => Task.FromResult(Stored);

    public Task<bool> HasCompletionAsync(
        Guid assignmentId,
        CancellationToken ct
    ) => Task.FromResult(Completed);

    public Task<AssignmentView> ReadViewAsync(
        LearningRelationship relationship,
        TeacherAssignment assignment,
        bool teacher,
        CancellationToken ct
    ) =>
        Task.FromResult(
            new AssignmentView(
                assignment.Id,
                relationship.Id,
                assignment.LessonId,
                "Lesson",
                assignment.Instructions,
                assignment.AssignedAt,
                assignment.DueAt,
                assignment.RequirePass,
                assignment.Revision,
                assignment.PreviousAssignmentId,
                "Test projection",
                null,
                null,
                assignment.CancelledAt,
                assignment.CancelReason,
                assignment.Feedback,
                assignment.FeedbackAt,
                true
            )
        );
}
