using EStudy.Application.Common;
using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Retention;
using EStudy.Infrastructure.SelfStudy.Curricula;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlCurriculumStore(StudyDbContext db)
    : ICurriculumQueries,
        ICurriculumSelections
{
    private IQueryable<CurriculumVersion> CurrentVersions(DateTimeOffset now)
    {
        var published = db.Set<CurriculumVersion>()
            .Where(version => version.PublishedAt <= now);
        return published.Where(version =>
            !published.Any(newer =>
                newer.PathId == version.PathId && newer.Number > version.Number
            )
        );
    }

    public async Task<IReadOnlyList<CurriculumSummaryResponse>> ListAsync(
        ProficiencyLevel? level,
        DateTimeOffset now,
        int offset,
        int take,
        CancellationToken ct
    )
    {
        var query = CurrentVersions(now).AsNoTracking();
        if (level is { } value)
            query = query.Where(version => version.Level == value);
        var rows = await query
            .OrderBy(version => version.Title)
            .ThenBy(version => version.Id)
            .Skip(offset)
            .Take(take)
            .ToListAsync(ct);
        return rows.Select(ToSummary).ToArray();
    }

    public Task<LearningPathSelectionResponse?> ActiveSelectionAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        Active(learnerId)
            .AsNoTracking()
            .Select(selection => new LearningPathSelectionResponse(
                selection.Id,
                selection.CurriculumVersionId,
                selection.SelectedAt
            ))
            .SingleOrDefaultAsync(ct);

    public async Task<CurriculumDetailProjection?> DetailAsync(
        Guid learnerId,
        Guid versionId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var versions = db.Set<CurriculumVersion>().AsNoTracking();
        var version = await versions
            .Where(row => row.Id == versionId && row.PublishedAt <= now)
            .Select(row => new
            {
                Row = row,
                CanSelect = CurrentVersions(now)
                    .Any(current => current.Id == row.Id),
            })
            .Where(row =>
                row.CanSelect
                || db.Set<LearnerPathSelection>()
                    .Any(selection =>
                        selection.LearnerId == learnerId
                        && selection.CurriculumVersionId == row.Row.Id
                    )
            )
            .SingleOrDefaultAsync(ct);
        if (version is null)
            return null;

        var chapters = db.Set<CurriculumChapter>()
            .AsNoTracking()
            .Where(chapter => chapter.CurriculumVersionId == versionId)
            .OrderBy(chapter => chapter.Position)
            .Take(CurriculumService.MaxDetailChapters + 1);
        var rows = await chapters.ToListAsync(ct);
        if (rows.Count > CurriculumService.MaxDetailChapters)
            throw new UseCaseException(
                409,
                "curriculum.content_limit",
                "This path exceeds the supported chapter limit."
            );

        var chapterIds = rows.Select(chapter => chapter.Id).ToArray();
        const int maxItems =
            CurriculumService.MaxDetailChapters
            * CurriculumService.MaxDetailItemsPerChapter;
        var items = await ResourceItems(learnerId)
            .Where(item => chapterIds.Contains(item.ChapterId))
            .OrderBy(item => item.ChapterId)
            .ThenBy(item => item.Position)
            .Take(maxItems + 1)
            .ToListAsync(ct);
        var byChapter = items.ToLookup(item => item.ChapterId);
        var vocabulary = items.Any(item => item.VocabularyGroupId.HasValue)
            ? await CurriculumStudyQueries.CompletedVocabularyGroupsAsync(
                db,
                learnerId,
                ct
            )
            : [];
        return new CurriculumDetailProjection(
            ToSummary(version.Row),
            rows.Select(chapter => new CurriculumChapterResponse(
                    chapter.Id,
                    chapter.Title,
                    chapter.Position,
                    byChapter[chapter.Id]
                        .OrderBy(item => item.Position)
                        .Select(item => new CurriculumItemResponse(
                            item.Id,
                            item.Title ?? "Học liệu hiện không khả dụng",
                            item.Position,
                            item.Kind.ToString(),
                            item.Title is not null,
                            item.IsCompleted
                                || (
                                    item.VocabularyGroupId is { } groupId
                                    && vocabulary.ContainsKey(groupId)
                                ),
                            item.HasPassed
                                || (
                                    item.VocabularyGroupId is { } passedGroupId
                                    && vocabulary.GetValueOrDefault(
                                        passedGroupId
                                    )
                                )
                        ))
                        .ToArray()
                ))
                .ToArray(),
            version.CanSelect
        );
    }

    public async Task<CurriculumLaunchTarget?> FindLaunchTargetAsync(
        Guid learnerId,
        Guid versionId,
        Guid chapterId,
        Guid itemId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var item = await ResourceItems(learnerId)
            .Where(row =>
                row.VersionId == versionId
                && row.ChapterId == chapterId
                && row.Id == itemId
                && row.Title != null
                && Active(learnerId)
                    .Any(selection =>
                        selection.CurriculumVersionId == row.VersionId
                    )
                && db.Set<CurriculumVersion>()
                    .Any(version =>
                        version.Id == row.VersionId
                        && version.PublishedAt <= now
                    )
            )
            .SingleOrDefaultAsync(ct);
        return item is null
            ? null
            : new CurriculumLaunchTarget(
                item.Kind.ToString(),
                item.CourseVersionId,
                item.LessonId,
                item.VocabularyCollectionSlug,
                item.VocabularyGroupId,
                item.EnrollmentId
            );
    }

    public Task<LearnerPathSelection?> FindActiveAsync(
        Guid learnerId,
        CancellationToken ct
    ) => Active(learnerId).SingleOrDefaultAsync(ct);

    public Task<CurriculumVersion?> FindSelectableVersionAsync(
        Guid versionId,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        CurrentVersions(now)
            .AsNoTracking()
            .SingleOrDefaultAsync(version => version.Id == versionId, ct);

    public void Add(LearnerPathSelection selection) =>
        db.Set<LearnerPathSelection>().Add(selection);

    public async Task<T> InTransactionAsync<T>(
        Guid learnerId,
        Func<Task<T>> operation,
        CancellationToken ct
    )
    {
        var resource = "EStudy:CurriculumSelection:" + learnerId.ToString("D");
        await using var transaction = await db.Database.BeginTransactionAsync(
            ct
        );
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51067, 'Could not lock the Learner path selection.', 1;
                """,
                ct
            );
        }
        catch (SqlException ex) when (ex.Number == 51067)
        {
            throw new UseCaseException(
                409,
                "curriculum.selection_busy",
                "Path selection is busy. Reload and retry."
            );
        }
        var result = await operation();
        await transaction.CommitAsync(ct);
        return result;
    }

    private IQueryable<LearnerPathSelection> Active(Guid learnerId) =>
        db.Set<LearnerPathSelection>()
            .Where(selection =>
                selection.LearnerId == learnerId && selection.EndedAt == null
            );

    private IQueryable<CurriculumResourceProjection> ResourceItems(
        Guid learnerId
    )
    {
        var enrollments = db
            .Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.UserId == learnerId);
        var complete = db
            .Sessions.AsNoTracking()
            .Where(session =>
                session.Status == SessionStatus.Completed
                && session.Completion != null
            );
        var authorizedVocabulary = AuthoredVocabulary
            .Active(db)
            .Where(entry => entry.LanguageCode == "en");
        var availableGroups =
            from row in db.Set<VocabularyGroupRow>()
            join collection in db.Set<VocabularyCollectionRow>()
                on row.CollectionId equals collection.Id
            where
                collection.IsPublished
                && db.Set<VocabularyGroupEntryRow>()
                    .Any(membership =>
                        membership.GroupId == row.Id
                        && authorizedVocabulary.Any(entry =>
                            entry.Id == membership.EntryId
                        )
                    )
            select new
            {
                row.Id,
                row.Title,
                row.CollectionId,
                collection.Slug,
            };
        return from item in db.Set<CurriculumItem>().AsNoTracking()
            let ownedEnrollmentId = enrollments
                .Where(enrollment =>
                    enrollment.CourseVersionId == item.CourseVersionId
                )
                .Select(enrollment => (Guid?)enrollment.Id)
                .FirstOrDefault()
            let publishedLessonTitle = (
                from lesson in db.Set<Lesson>()
                join version in db.CourseVersions
                    on EF.Property<Guid>(
                        lesson,
                        "CourseVersionId"
                    ) equals version.Id
                where
                    lesson.Id == item.LessonId
                    && version.Id == item.CourseVersionId
                    && version.Status == PublicationStatus.Published
                    && !db.Set<CourseVersionAccessBlock>()
                        .Any(block => block.CourseVersionId == version.Id)
                    && (
                        item.Kind != CurriculumResourceKind.GrammarLesson
                        || version.Topics.Any(topic => topic.Slug == "grammar")
                    )
                    && (
                        ownedEnrollmentId != null
                        || db.Set<PublicationWindow>()
                            .Any(window =>
                                window.CourseVersionId == version.Id
                                && window.EndedAt == null
                            )
                    )
                select lesson.Title
            ).FirstOrDefault()
            let title = item.Kind == CurriculumResourceKind.VocabularyGroup
                ? availableGroups
                    .Where(row =>
                        row.Id == item.VocabularyGroupId
                        && row.CollectionId == item.VocabularyCollectionId
                    )
                    .Select(row => row.Title)
                    .FirstOrDefault()
                : publishedLessonTitle
            select new CurriculumResourceProjection
            {
                Id = item.Id,
                VersionId = item.CurriculumVersionId,
                ChapterId = item.ChapterId,
                Position = item.Position,
                Kind = item.Kind,
                Title = title,
                IsCompleted = complete.Any(session =>
                    session.EnrollmentId == ownedEnrollmentId
                    && session.CourseVersionId == item.CourseVersionId
                    && session.LessonId == item.LessonId
                ),
                HasPassed = complete.Any(session =>
                    session.EnrollmentId == ownedEnrollmentId
                    && session.CourseVersionId == item.CourseVersionId
                    && session.LessonId == item.LessonId
                    && session.Completion!.Passed == true
                ),
                CourseVersionId = item.CourseVersionId,
                LessonId = item.LessonId,
                VocabularyCollectionSlug = availableGroups
                    .Where(row =>
                        row.Id == item.VocabularyGroupId
                        && row.CollectionId == item.VocabularyCollectionId
                    )
                    .Select(row => row.Slug)
                    .FirstOrDefault(),
                VocabularyGroupId = item.VocabularyGroupId,
                EnrollmentId = ownedEnrollmentId,
            };
    }

    private static CurriculumSummaryResponse ToSummary(
        CurriculumVersion version
    ) =>
        new(
            version.Id,
            version.PathId,
            version.Number,
            version.Title,
            version.Level.ToString()
        );
}
