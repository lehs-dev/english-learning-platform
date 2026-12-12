using EStudy.Application.Common;
using EStudy.Application.Learning;
using EStudy.Core.Tests.Engagement;
using EStudy.Domain.Engagement;

namespace EStudy.Core.Tests.Learning;

internal sealed class InMemoryLessonCompletion(InMemoryStudyDays days)
    : ILessonCompletionStore,
        IUnitOfWork
{
    internal Guid? LogicalLessonId;
    internal bool PriorCompletion;
    internal bool PriorPerfectCompletion;
    internal bool UnknownProvenance;
    internal bool AwardExists;
    internal CompletionSectionTarget? Target;
    internal readonly List<CompletionSectionOccurrence> Sections = [];
    internal readonly List<CompletionSectionMember> Members = [];
    internal readonly List<Guid> CompletedLessons = [];
    internal readonly List<XpGrant> StagedAwards = [];
    internal readonly List<XpGrant> CommittedAwards = [];
    internal Exception? SaveError;

    public Task<Guid?> FindLogicalLessonIdAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    )
    {
        days.Events.Add("lesson:logical");
        return Task.FromResult(LogicalLessonId);
    }

    public Task<bool> HasPriorCompletionAsync(
        Guid learnerId,
        Guid logicalLessonId,
        CancellationToken ct
    )
    {
        days.Events.Add("history:completion");
        return Task.FromResult(PriorCompletion);
    }

    public Task<bool> HasPriorPerfectCompletionAsync(
        Guid learnerId,
        Guid logicalLessonId,
        CancellationToken ct
    )
    {
        days.Events.Add("history:perfect");
        return Task.FromResult(PriorPerfectCompletion);
    }

    public Task<CompletionSectionTarget?> FindSectionAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    )
    {
        days.Events.Add("section:target");
        return Task.FromResult(Target);
    }

    public Task AcquirePublicationAsync(Guid courseId, CancellationToken ct)
    {
        days.Events.Add("publication:shared");
        return Task.CompletedTask;
    }

    public Task<bool> HasUnknownPublishedProvenanceAsync(
        Guid courseId,
        CancellationToken ct
    )
    {
        days.Events.Add("section:provenance");
        return Task.FromResult(UnknownProvenance);
    }

    public Task<
        IReadOnlyList<CompletionSectionOccurrence>
    > ReadPublishedSectionsAsync(
        Guid courseId,
        Guid logicalSectionId,
        CancellationToken ct
    )
    {
        days.Events.Add("section:versions");
        return Task.FromResult<IReadOnlyList<CompletionSectionOccurrence>>(
            Sections
        );
    }

    public Task<IReadOnlyList<CompletionSectionMember>> ReadSectionMembersAsync(
        IReadOnlyList<Guid> sectionIds,
        CancellationToken ct
    )
    {
        days.Events.Add("section:members");
        return Task.FromResult<IReadOnlyList<CompletionSectionMember>>(Members);
    }

    public Task<bool> HasAwardAsync(
        Guid learnerId,
        string sourceKey,
        CancellationToken ct
    )
    {
        days.Events.Add("section:award");
        return Task.FromResult(AwardExists);
    }

    public Task<IReadOnlyList<Guid>> ReadCompletedLessonsAsync(
        Guid learnerId,
        Guid courseId,
        IReadOnlyList<Guid> logicalLessonIds,
        CancellationToken ct
    )
    {
        days.Events.Add("section:history");
        return Task.FromResult<IReadOnlyList<Guid>>(CompletedLessons);
    }

    public void AddAward(
        Guid learnerId,
        XpGrant grant,
        Guid sessionId,
        DateTimeOffset at
    )
    {
        days.Events.Add("award:" + grant.Kind);
        StagedAwards.Add(grant);
    }

    public Task<IReadOnlyList<CompletionXpDto>> ReadXpAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlyList<CompletionXpDto>>(
            CommittedAwards
                .Select(grant => new CompletionXpDto(
                    grant.Kind.ToString(),
                    grant.Delta
                ))
                .ToArray()
        );

    public async Task CommitAsync(CancellationToken ct)
    {
        days.Events.Add("completion:save");
        if (SaveError is { } error)
            throw error;
        await days.SaveAsync(ct);
        CommittedAwards.AddRange(StagedAwards);
    }
}
