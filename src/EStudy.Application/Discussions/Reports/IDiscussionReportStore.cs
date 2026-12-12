namespace EStudy.Application.Discussions;

public interface IDiscussionReportStore
{
    Task<DiscussionReportSnapshot?> FindAsync(
        Guid reportId,
        CancellationToken cancellationToken
    );
    Task<bool> ExistsAsync(
        Guid commentId,
        Guid reporterId,
        CancellationToken cancellationToken
    );
    void Add(DiscussionReportSnapshot report);
    void Update(DiscussionReportSnapshot report, Guid expectedRevision);
}
