using EStudy.Domain.Engagement;

namespace EStudy.Application.Learning;

public interface ILessonCompletionStore
{
    Task<Guid?> FindLogicalLessonIdAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    );
    Task<bool> HasPriorCompletionAsync(
        Guid learnerId,
        Guid logicalLessonId,
        CancellationToken ct
    );
    Task<bool> HasPriorPerfectCompletionAsync(
        Guid learnerId,
        Guid logicalLessonId,
        CancellationToken ct
    );
    Task<CompletionSectionTarget?> FindSectionAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    );
    Task AcquirePublicationAsync(Guid courseId, CancellationToken ct);
    Task<bool> HasUnknownPublishedProvenanceAsync(
        Guid courseId,
        CancellationToken ct
    );
    Task<IReadOnlyList<CompletionSectionOccurrence>> ReadPublishedSectionsAsync(
        Guid courseId,
        Guid logicalSectionId,
        CancellationToken ct
    );
    Task<IReadOnlyList<CompletionSectionMember>> ReadSectionMembersAsync(
        IReadOnlyList<Guid> sectionIds,
        CancellationToken ct
    );
    Task<bool> HasAwardAsync(
        Guid learnerId,
        string sourceKey,
        CancellationToken ct
    );
    Task<IReadOnlyList<Guid>> ReadCompletedLessonsAsync(
        Guid learnerId,
        Guid courseId,
        IReadOnlyList<Guid> logicalLessonIds,
        CancellationToken ct
    );
    void AddAward(
        Guid learnerId,
        XpGrant grant,
        Guid sessionId,
        DateTimeOffset at
    );
    Task<IReadOnlyList<CompletionXpDto>> ReadXpAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    );
}
