using EStudy.Application.Learning;
using EStudy.Domain.Learning;

namespace EStudy.Core.Tests.Learning;

internal sealed class InMemoryGuidedRelationships(
    TeacherGuidanceTestContext context,
    LearningRelationship replay
) : IGuidedRelationshipStore
{
    public Task<LearningRelationship?> FindJoinReplayAsync(
        Guid requestId,
        CancellationToken ct
    )
    {
        context.Events.Add("join-replay");
        return Task.FromResult<LearningRelationship?>(replay);
    }

    public Task<LearningRelationship?> FindForLearnerAsync(
        Guid relationshipId,
        Guid learnerId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<bool> HasTransferSuccessorAsync(
        LearningRelationship previous,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<bool> IsEnrollmentAvailableAsync(
        Guid enrollmentId,
        Guid learnerId,
        Guid versionId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<bool> IsPublishedVersionAvailableAsync(
        Guid versionId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<GuidedCourseSnapshot> ReadCourseAsync(
        Guid versionId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<GuidedPage<TransferChoice>> ReadTransferChoicesAsync(
        GuidedCourseSnapshot course,
        Guid previousTeacherId,
        int page,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<bool> IsVersionOfCourseAsync(
        Guid versionId,
        Guid courseId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<Enrollment> ReadEnrollmentAsync(
        Guid enrollmentId,
        Guid learnerId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<LearningRelationship?> FindOpenAsync(
        Guid enrollmentId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<bool> IsActiveAsync(
        Guid relationshipId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public void Add(LearningRelationship relationship) =>
        throw new NotSupportedException();

    public Task<GuidedPage<GuidedRelationshipView>> ReadLearnerPageAsync(
        Guid learnerId,
        int page,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<GuidedPage<GuidedRelationshipView>> ReadTeacherPageAsync(
        Guid teacherId,
        int page,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<LearningRelationship?> FindScopedAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<bool> IsScopedAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<ScopedTeacherProgress> ReadProgressAsync(
        LearningRelationship relationship,
        string courseTitle,
        int page,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<LearningRelationship?> FindOwnedAsync(
        Guid relationshipId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<GuidedRelationshipView> ReadViewAsync(
        LearningRelationship relationship,
        CancellationToken ct
    ) => throw new NotSupportedException();
}
