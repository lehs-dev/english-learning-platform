namespace EStudy.Application.Content;

public interface IEditorialReviewQueries
{
    Task<EditorialReviewPage> ListAsync(
        EditorialReviewFilter filter,
        CancellationToken ct
    );
    Task<EditorialReviewItem?> FindItemAsync(
        Guid versionId,
        CancellationToken ct
    );
    Task<EditorialReviewDetail?> DetailAsync(
        EditorialReviewItem item,
        CancellationToken ct
    );
}
