using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;

namespace EStudy.Application.Learning;

public sealed record CurriculumSummaryDto(Guid Id, Guid PathId, int Number, string Title, string Level);
public sealed record PathSelectionDto(Guid Id, Guid CurriculumVersionId, DateTimeOffset SelectedAt);
public sealed record CurriculumItemDto(Guid Id, string Title, int Position, string Kind,
    bool IsAvailable, bool IsCompleted, bool HasPassed);
public sealed record CurriculumChapterDto(Guid Id, string Title, int Position, IReadOnlyList<CurriculumItemDto> Items);
public sealed record CurriculumDetailData(CurriculumSummaryDto Version, IReadOnlyList<CurriculumChapterDto> Chapters, bool CanSelect = false);
public sealed record CurriculumLaunchTarget(string Kind, Guid? CourseVersionId, Guid? LessonId,
    string? VocabularyCollectionSlug, Guid? VocabularyGroupId, Guid? EnrollmentId = null);

public sealed record CurriculumPage(Guid AccountId, IReadOnlyList<CurriculumSummaryDto> Items, bool HasMore,
    PathSelectionDto? Selection);
public sealed record CurriculumDetail(Guid AccountId, CurriculumSummaryDto Version, IReadOnlyList<CurriculumChapterDto> Chapters,
    Guid? NextItemId, PathSelectionDto? Selection, Guid? SelectedChapterId, bool CanSelect);
public sealed record CurriculumSelectionView(Guid AccountId, PathSelectionDto Selection);
public sealed record CurriculumLaunchView(Guid AccountId, CurriculumLaunchTarget Target);

public interface ICurriculumQueries
{
    // Latest published version per path as of now, then level filter, stable order and page.
    Task<IReadOnlyList<CurriculumSummaryDto>> ListAsync(ProficiencyLevel? level, DateTimeOffset now, int offset, int take, CancellationToken ct);
    Task<PathSelectionDto?> ActiveSelectionAsync(Guid learnerId, CancellationToken ct);

    // Current published version or a published version the learner selected in the past.
    // Order by position then ID. Project owned pinned lesson facts and live resource availability.
    // Bound projections at MaxDetailChapters + 1 and MaxDetailItemsPerChapter + 1 for overflow detection.
    Task<CurriculumDetailData?> DetailAsync(Guid learnerId, Guid versionId, DateTimeOffset now, CancellationToken ct);

    // Exact version/chapter/item, caller's active selection, available typed reference.
    // Return an existing EnrollmentId only when owned and pinned to that exact course version.
    Task<CurriculumLaunchTarget?> FindLaunchTargetAsync(Guid learnerId, Guid versionId, Guid chapterId, Guid itemId,
        DateTimeOffset now, CancellationToken ct);
}

public interface ICurriculumSelections
{
    Task<LearnerPathSelection?> FindActiveAsync(Guid learnerId, CancellationToken ct);
    Task<CurriculumVersion?> FindSelectableVersionAsync(Guid versionId, DateTimeOffset now, CancellationToken ct);
    void Add(LearnerPathSelection selection);

    // Serialize changes for one learner before reading the active selection and roll back on failure.
    Task<T> InTransactionAsync<T>(Guid learnerId, Func<Task<T>> operation, CancellationToken ct);
}

public sealed class CurriculumUseCases(ICurriculumQueries queries, ICurriculumSelections selections,
    IUnitOfWork unitOfWork, LearnerOnboarding onboarding, TimeProvider clock)
{
    public const int MaxDetailChapters = 50;
    public const int MaxDetailItemsPerChapter = 100;
    private const int PageSize = 20;
    private const int MaxPage = 1000;

    public async Task<CurriculumPage> ListAsync(Actor actor, string? level, int page, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (page is < 1 or > MaxPage)
            throw new UseCaseException(400, "curriculum.invalid_page", "Page must be between 1 and 1000.");
        var rows = await queries.ListAsync(ParseLevel(level), clock.GetUtcNow(), (page - 1) * PageSize, PageSize + 1, ct);
        var selection = await queries.ActiveSelectionAsync(actor.Id, ct);
        return new(actor.Id, rows.Take(PageSize).ToArray(), page < MaxPage && rows.Count > PageSize, selection);
    }

    public async Task<CurriculumDetail> DetailAsync(Actor actor, Guid versionId, Guid? chapterId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (versionId == Guid.Empty)
            throw VersionNotFound();
        var detail = await queries.DetailAsync(actor.Id, versionId, clock.GetUtcNow(), ct) ?? throw VersionNotFound();
        if (detail.Chapters.Count > MaxDetailChapters || detail.Chapters.Any(chapter => chapter.Items.Count > MaxDetailItemsPerChapter))
            throw new UseCaseException(409, "curriculum.content_limit", "This path exceeds the supported chapter or activity limit.");
        if (chapterId is Guid requested && !detail.Chapters.Any(chapter => chapter.Id == requested))
            throw new UseCaseException(404, "curriculum.chapter_not_found", "Chapter not found in this path version.");

        var next = detail.Chapters.SelectMany(chapter => chapter.Items).FirstOrDefault(item => item.IsAvailable && !item.IsCompleted);
        var selection = await queries.ActiveSelectionAsync(actor.Id, ct);
        return new(actor.Id, detail.Version, detail.Chapters, next?.Id, selection, chapterId, detail.CanSelect);
    }

    public async Task<CurriculumSelectionView> SelectAsync(Actor actor, Guid versionId, Guid expectedAccountId,
        Guid? expectedSelectionId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (actor.Id != expectedAccountId)
            throw new UseCaseException(409, "curriculum.account_changed", "Account changed. Reload before choosing a path.");
        if (versionId == Guid.Empty)
            throw VersionNotFound();

        var selected = await selections.InTransactionAsync(actor.Id, async () =>
        {
            var current = await selections.FindActiveAsync(actor.Id, ct);
            if (current?.Id != expectedSelectionId)
                throw new UseCaseException(409, "curriculum.selection_changed", "Reload the current path selection.");
            if (current?.CurriculumVersionId == versionId)
                return current;

            var now = clock.GetUtcNow();
            var version = await selections.FindSelectableVersionAsync(versionId, now, ct) ?? throw VersionNotFound();
            var nextId = Guid.NewGuid();
            LearnerPathSelection next;
            try
            {
                next = current is null ? LearnerPathSelection.Select(nextId, actor.Id, version, now) :
                    current.SwitchTo(nextId, version, now);
            }
            catch (DomainException ex)
            {
                throw new UseCaseException(409, ex.Code, ex.Message);
            }

            // Release the filtered unique slot before inserting its replacement.
            // Both saves are inside the same learner-scoped transaction.
            if (current is not null)
                await unitOfWork.CommitAsync(ct);
            selections.Add(next);
            await unitOfWork.CommitAsync(ct);
            return next;
        }, ct);
        return new(actor.Id, new(selected.Id, selected.CurriculumVersionId, selected.SelectedAt));
    }

    public async Task<CurriculumLaunchView> ResolveLaunchAsync(Actor actor, Guid versionId, Guid chapterId, Guid itemId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var target = versionId == Guid.Empty || chapterId == Guid.Empty || itemId == Guid.Empty ? null :
            await queries.FindLaunchTargetAsync(actor.Id, versionId, chapterId, itemId, clock.GetUtcNow(), ct);
        if (target is null)
            throw new UseCaseException(404, "curriculum.item_not_found", "Activity is not available in the selected path.");

        return new(actor.Id, target);
    }

    private static ProficiencyLevel? ParseLevel(string? level)
    {
        if (string.IsNullOrWhiteSpace(level))
            return null;
        var value = level.Trim();
        if (Enum.TryParse<ProficiencyLevel>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) &&
            string.Equals(parsed.ToString(), value, StringComparison.OrdinalIgnoreCase))
            return parsed;
        throw new UseCaseException(400, "curriculum.invalid_level", "Choose a level between A1 and C2.");
    }

    private static UseCaseException VersionNotFound() => new(404, "curriculum.version_not_found", "Path version not found.");
}
