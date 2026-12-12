namespace EStudy.Application.Retention;

// Only published collections. Apply both group facets to the same group,
// then page ordered collection summaries. Return groups by position, then ID.
// Entry pages require the exact collection/group pair and exclude retired
// or unapproved senses before paging by membership position, then entry ID.
public interface IVocabularyCollectionQueries
{
    Task<IReadOnlyList<VocabularyCollectionSummaryDto>> ListAsync(
        VocabularyCollectionFilter filter,
        int skip,
        int take,
        CancellationToken ct
    );
    Task<VocabularyCollectionDetailDto?> DetailAsync(
        string slug,
        CancellationToken ct
    );

    // Null means no visible matching group. A visible group can have zero entries.
    Task<IReadOnlyList<VocabularyEntryDto>?> EntriesAsync(
        string slug,
        Guid groupId,
        int skip,
        int take,
        CancellationToken ct
    );
}
