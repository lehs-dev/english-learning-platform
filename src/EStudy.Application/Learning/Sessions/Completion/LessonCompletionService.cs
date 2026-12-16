using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed class LessonCompletionService(
    ILessonCompletionStore store,
    IUnitOfWork unitOfWork,
    StudyDayService studyDays
)
{
    public async Task CommitAsync(
        Guid learnerId,
        Session completed,
        ObservedStudyInterval? interval,
        CancellationToken ct
    )
    {
        if (
            completed.Status != SessionStatus.Completed
            || completed.CompletedAt is not { } at
            || completed.Completion is null
        )
            throw new InvalidOperationException(
                "A finalized session is required."
            );

        await using var transaction = await studyDays.BeginCourseActivityAsync(
            learnerId,
            completed,
            at,
            ct
        );
        if (interval is not null)
        {
            studyDays.StageSessionObservation(completed, interval, at);
            await studyDays.StageIntervalAsync(learnerId, interval, at, ct);
        }
        var day = await studyDays.StageDayAsync(learnerId, at, ct);
        day.QualifyFromCompletion(completed.Id, at);

        var logicalLessonId = await store.FindLogicalLessonIdAsync(
            completed.LessonId,
            completed.CourseVersionId,
            ct
        );
        if (logicalLessonId is { } knownId && knownId != Guid.Empty)
        {
            await StageLessonAwardsAsync(learnerId, completed, at, knownId, ct);
            await StageSectionAwardAsync(learnerId, completed, at, knownId, ct);
        }
        await unitOfWork.CommitAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public Task<IReadOnlyList<CompletionXpDto>> ReadXpAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    ) => store.ReadXpAsync(learnerId, sessionId, ct);

    private async Task StageLessonAwardsAsync(
        Guid learnerId,
        Session completed,
        DateTimeOffset at,
        Guid logicalLessonId,
        CancellationToken ct
    )
    {
        // Existing completions establish eligibility; refactoring must not backfill historical awards.
        if (
            !await store.HasPriorCompletionAsync(learnerId, logicalLessonId, ct)
        )
            store.AddAward(
                learnerId,
                XpGrant.LessonCompleted(logicalLessonId),
                completed.Id,
                at
            );
        if (
            XpGrant.LessonPerfect(logicalLessonId, completed.IsPerfect)
                is { } perfect
            && !await store.HasPriorPerfectCompletionAsync(
                learnerId,
                logicalLessonId,
                ct
            )
        )
            store.AddAward(learnerId, perfect, completed.Id, at);
    }

    private async Task StageSectionAwardAsync(
        Guid learnerId,
        Session completed,
        DateTimeOffset at,
        Guid logicalLessonId,
        CancellationToken ct
    )
    {
        var target = await store.FindSectionAsync(
            completed.LessonId,
            completed.CourseVersionId,
            ct
        );
        if (
            target?.LogicalSectionId is not Guid sectionId
            || sectionId == Guid.Empty
        )
            return;

        // Composition eligibility is serialized with publication and takedown in the same transaction.
        await store.AcquirePublicationAsync(target.CourseId, ct);
        if (await store.HasUnknownPublishedProvenanceAsync(target.CourseId, ct))
            return;
        var occurrences = await store.ReadPublishedSectionsAsync(
            target.CourseId,
            sectionId,
            ct
        );
        if (
            !occurrences.Any(section =>
                section.VersionId == completed.CourseVersionId
            )
        )
            return;
        var members = await store.ReadSectionMembersAsync(
            occurrences.Select(section => section.SectionId).ToArray(),
            ct
        );
        var required = SectionCompletionPolicy.RequiredLessons(
            completed.CourseVersionId,
            logicalLessonId,
            occurrences,
            members
        );
        if (required is null)
            return;
        var grant = XpGrant.SectionCompleted(sectionId);
        if (await store.HasAwardAsync(learnerId, grant.SourceKey, ct))
            return;
        var prior = await store.ReadCompletedLessonsAsync(
            learnerId,
            target.CourseId,
            required.ToArray(),
            ct
        );
        if (
            SectionCompletionPolicy.CrossesCompletionBoundary(
                required,
                logicalLessonId,
                prior
            )
        )
            store.AddAward(learnerId, grant, completed.Id, at);
    }
}
