using EStudy.Application.Retention;
using EStudy.Domain.Content;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Retention;

internal sealed class SqlVocabularyCollections(StudyDbContext db)
    : IVocabularyCollectionQueries
{
    private IQueryable<VocabularyCollectionRow> PublishedCollections =>
        db.Set<VocabularyCollectionRow>()
            .AsNoTracking()
            .Where(collection => collection.IsPublished);

    public async Task<IReadOnlyList<VocabularyCollectionSummaryDto>> ListAsync(
        VocabularyCollectionFilter filter,
        int skip,
        int take,
        CancellationToken ct
    )
    {
        var collections = PublishedCollections;
        if (filter.Level.HasValue || filter.TopicSlug is not null)
        {
            var groups = db.Set<VocabularyGroupRow>().AsNoTracking();
            if (filter.Level is { } level)
                groups = groups.Where(group => group.Level == level);
            if (filter.TopicSlug is { } slug)
                groups = groups.Where(group =>
                    db.Set<Topic>()
                        .Any(topic =>
                            topic.Id == group.TopicId && topic.Slug == slug
                        )
                );
            collections = collections.Where(collection =>
                groups.Any(group => group.CollectionId == collection.Id)
            );
        }
        if (filter.Search is { } text)
            collections = collections.Where(collection =>
                collection.Title.Contains(text)
            );
        return await collections
            .OrderBy(collection => collection.Title)
            .ThenBy(collection => collection.Slug)
            .Skip(skip)
            .Take(take)
            .Select(collection => new VocabularyCollectionSummaryDto(
                collection.Id,
                collection.Slug,
                collection.Title
            ))
            .ToListAsync(ct);
    }

    public async Task<VocabularyCollectionDetailDto?> DetailAsync(
        string slug,
        CancellationToken ct
    )
    {
        var collection = await PublishedCollections
            .Where(item => item.Slug == slug)
            .Select(item => new VocabularyCollectionSummaryDto(
                item.Id,
                item.Slug,
                item.Title
            ))
            .SingleOrDefaultAsync(ct);
        if (collection is null)
            return null;
        var groups = await (
            from row in db.Set<VocabularyGroupRow>().AsNoTracking()
            join topic in db.Set<Topic>() on row.TopicId equals topic.Id
            where row.CollectionId == collection.Id
            orderby row.Position
            select new
            {
                row.Id,
                row.Title,
                row.Level,
                TopicSlug = topic.Slug,
                row.Position,
            }
        ).ToListAsync(ct);
        return new VocabularyCollectionDetailDto(
            collection,
            groups
                .Select(group => new VocabularyGroupDto(
                    group.Id,
                    group.Title,
                    group.Level.ToString(),
                    group.TopicSlug,
                    group.Position
                ))
                .ToArray()
        );
    }

    public async Task<IReadOnlyList<VocabularyEntryDto>?> EntriesAsync(
        string slug,
        Guid groupId,
        int skip,
        int take,
        CancellationToken ct
    )
    {
        var groupIds =
            from row in db.Set<VocabularyGroupRow>().AsNoTracking()
            join collection in PublishedCollections
                on row.CollectionId equals collection.Id
            where row.Id == groupId && collection.Slug == slug
            select row.Id;
        if (!await groupIds.AnyAsync(ct))
            return null;

        var entries =
            from membership in db.Set<VocabularyGroupEntryRow>().AsNoTracking()
            join entry in AuthoredVocabulary.Active(db)
                on membership.EntryId equals entry.Id
            where
                groupIds.Contains(membership.GroupId)
                && entry.LanguageCode == "en"
            orderby membership.Position
            select entry;
        var rows = await entries.Skip(skip).Take(take).ToListAsync(ct);
        // Curated text rights do not establish entitlement to audio assets.
        return rows.Select(entry =>
                VocabularyUseCases.ToDto(entry) with
                {
                    AudioUrl = null,
                    AudioAccent = null,
                    AudioSource = null,
                    AudioLicenseCode = null,
                    AudioAttribution = null,
                }
            )
            .ToArray();
    }
}
