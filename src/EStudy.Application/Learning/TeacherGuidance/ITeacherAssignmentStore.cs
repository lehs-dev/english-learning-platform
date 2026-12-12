using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface ITeacherAssignmentStore
{
    Task<LearningRelationship?> FindRelationshipAsync(
        Guid relationshipId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    );
    Task<Guid> ReadCourseIdAsync(Guid versionId, CancellationToken ct);
    Task<bool> IsActiveRelationshipAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    );
    Task<GuidedPage<AssignmentView>> ReadPageAsync(
        LearningRelationship relationship,
        int page,
        bool teacher,
        CancellationToken ct
    );
    Task<TeacherAssignment?> FindPredecessorAsync(
        Guid assignmentId,
        Guid relationshipId,
        Guid lessonId,
        CancellationToken ct
    );
    Task<TeacherAssignment?> FindReplayAsync(
        Guid requestId,
        CancellationToken ct
    );
    Task<bool> ExistsAsync(
        Guid relationshipId,
        Guid lessonId,
        Guid? previousAssignmentId,
        CancellationToken ct
    );
    Task<bool> LessonExistsAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    );
    Task<bool> LessonHasExerciseAsync(Guid lessonId, CancellationToken ct);
    void Add(TeacherAssignment assignment);
    Task<TeacherAssignment?> FindOwnedAsync(
        Guid assignmentId,
        Guid relationshipId,
        CancellationToken ct
    );
    Task<bool> HasCompletionAsync(Guid assignmentId, CancellationToken ct);
    Task<AssignmentView> ReadViewAsync(
        LearningRelationship relationship,
        TeacherAssignment assignment,
        bool teacher,
        CancellationToken ct
    );
}
