namespace EStudy.Application.Retention;

public interface IVocabularyReviewQueries
{
    // One UTC cutoff for count and page; only this learner, unsuspended,
    // DueAt <= cutoff, ordered by DueAt then Id, with bounded paging.
    Task<DueVocabularyPage> DueAsync(
        Guid userId,
        DateTimeOffset cutoff,
        int page,
        int pageSize,
        CancellationToken ct
    );
}
