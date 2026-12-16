using EStudy.Domain.Content;

namespace EStudy.Application.Learning;

public interface ICurriculumQueries
{
    // Latest published version per path as of now, then level filter, stable order and page.
    Task<IReadOnlyList<CurriculumSummaryResponse>> ListAsync(
        ProficiencyLevel? level,
        DateTimeOffset now,
        int offset,
        int take,
        CancellationToken ct
    );
    Task<LearningPathSelectionResponse?> ActiveSelectionAsync(
        Guid learnerId,
        CancellationToken ct
    );

    // Current published version or a published version the learner selected in the past.
    // Order by position then ID. Project owned pinned lesson facts and live resource availability.
    // Bound projections at MaxDetailChapters + 1 and MaxDetailItemsPerChapter + 1 for overflow detection.
    Task<CurriculumDetailProjection?> DetailAsync(
        Guid learnerId,
        Guid versionId,
        DateTimeOffset now,
        CancellationToken ct
    );

    // Exact version/chapter/item, caller's active selection, available typed reference.
    // Return an existing EnrollmentId only when owned and pinned to that exact course version.
    Task<CurriculumLaunchTarget?> FindLaunchTargetAsync(
        Guid learnerId,
        Guid versionId,
        Guid chapterId,
        Guid itemId,
        DateTimeOffset now,
        CancellationToken ct
    );
}
