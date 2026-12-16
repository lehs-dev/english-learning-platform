using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface IGuidedRelationshipStore
{
    Task<LearningRelationship?> FindForLearnerAsync(
        Guid relationshipId,
        Guid learnerId,
        CancellationToken ct
    );
    Task<bool> HasTransferSuccessorAsync(
        LearningRelationship previous,
        CancellationToken ct
    );
    Task<bool> IsEnrollmentAvailableAsync(
        Guid enrollmentId,
        Guid learnerId,
        Guid versionId,
        CancellationToken ct
    );
    Task<bool> IsPublishedVersionAvailableAsync(
        Guid versionId,
        CancellationToken ct
    );
    Task<GuidedCourseSnapshot> ReadCourseAsync(
        Guid versionId,
        CancellationToken ct
    );
    Task<GuidedPage<TransferChoice>> ReadTransferChoicesAsync(
        GuidedCourseSnapshot course,
        Guid previousTeacherId,
        int page,
        CancellationToken ct
    );
    Task<LearningRelationship?> FindJoinReplayAsync(
        Guid requestId,
        CancellationToken ct
    );
    Task<bool> IsVersionOfCourseAsync(
        Guid versionId,
        Guid courseId,
        CancellationToken ct
    );
    Task<Enrollment> ReadEnrollmentAsync(
        Guid enrollmentId,
        Guid learnerId,
        CancellationToken ct
    );
    Task<LearningRelationship?> FindOpenAsync(
        Guid enrollmentId,
        CancellationToken ct
    );
    Task<bool> IsActiveAsync(Guid relationshipId, CancellationToken ct);
    void Add(LearningRelationship relationship);
    Task<GuidedPage<GuidedRelationshipView>> ReadLearnerPageAsync(
        Guid learnerId,
        int page,
        CancellationToken ct
    );
    Task<GuidedPage<GuidedRelationshipView>> ReadTeacherPageAsync(
        Guid teacherId,
        int page,
        CancellationToken ct
    );
    Task<LearningRelationship?> FindScopedAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    );
    Task<bool> IsScopedAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    );
    Task<ScopedTeacherProgress> ReadProgressAsync(
        LearningRelationship relationship,
        string courseTitle,
        int page,
        CancellationToken ct
    );
    Task<LearningRelationship?> FindOwnedAsync(
        Guid relationshipId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    );
    Task<GuidedRelationshipView> ReadViewAsync(
        LearningRelationship relationship,
        CancellationToken ct
    );
}
