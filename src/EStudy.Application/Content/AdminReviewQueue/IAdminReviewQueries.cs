namespace EStudy.Application.Content;

public interface IAdminReviewQueries
{
    Task<AdminReviewQueuePage> ListAsync(
        AdminReviewQueueFilter filter,
        CancellationToken ct
    );
    Task<AdminReviewQueueItem?> FindItemAsync(
        Guid versionId,
        CancellationToken ct
    );
    Task<AdminReviewDetail?> DetailAsync(
        AdminReviewQueueItem item,
        CancellationToken ct
    );
}
