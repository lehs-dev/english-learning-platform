using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed record AdminReviewQueueItem(Guid CourseVersionId, Guid CourseId, int VersionNumber,
    string Title, string Level, string Status, Guid Revision, Guid? ReviewRequestId, int? Round, string Provenance,
    Guid? AssignedReviewerId = null, Guid? AssignmentRevision = null, string? TeacherName = null);
public sealed record AdminReviewQueuePage(IReadOnlyList<AdminReviewQueueItem> Items, int Total, int Page, int PageSize, int TotalPages);
public sealed record AdminReviewDetail(AdminReviewQueueItem Item, CourseDto Content, Guid? ReviewerId,
    Guid? ActivePublicationVersionId = null);
public sealed record AdminReviewQueueFilter(PublicationStatus? Status, int Page, int PageSize, string? Search = null);

public interface IAdminReviewQueries
{
    Task<AdminReviewQueuePage> ListAsync(AdminReviewQueueFilter filter, CancellationToken ct);
    Task<AdminReviewQueueItem?> FindItemAsync(Guid versionId, CancellationToken ct);
    Task<AdminReviewDetail?> DetailAsync(AdminReviewQueueItem item, CancellationToken ct);
}

public sealed class AdminReviewQueue(IAdminReviewQueries queries)
{
    public async Task<AdminReviewQueuePage> ListAsync(Actor actor, string? status, int page, int pageSize, CancellationToken ct, string? search = null)
    {
        RequireReview(actor);
        if (page < 1 || page > 1000000 || pageSize < 1 || pageSize > 50)
            throw new UseCaseException(400, "content.invalid_pagination", "Page must be 1–1000000 and page size 1–50.");
        PublicationStatus? filter = status switch
        {
            null => null,
            "InReview" => PublicationStatus.InReview,
            "Approved" => PublicationStatus.Approved,
            "ChangesRequested" => PublicationStatus.ChangesRequested,
            _ => throw new UseCaseException(400, "content.invalid_review_status", "Choose InReview, ChangesRequested or Approved.")
        };
        if (search?.Length > 160)
            throw new UseCaseException(400, "content.invalid_search", "Tìm kiếm tối đa 160 ký tự.");
        return await queries.ListAsync(new AdminReviewQueueFilter(filter, page, pageSize, search?.Trim()), ct);
    }

    public async Task<AdminReviewDetail> DetailAsync(Actor actor, Guid versionId, Guid revision, Guid? requestId, CancellationToken ct)
    {
        RequireReview(actor);
        var item = await queries.FindItemAsync(versionId, ct) ?? throw NotFound();
        if (item.Status == "InReview" && item.AssignedReviewerId is Guid id && id != actor.Id && !actor.Has(Permissions.AssignRoles))
            throw new UseCaseException(403, "content.reviewer_assigned", "Vòng duyệt này đã có người phụ trách.");
        if (revision != item.Revision)
            throw Stale();
        if (requestId is null && item.ReviewRequestId.HasValue)
            throw new UseCaseException(400, "content.review_request_required", "Choose a review request from the queue.");
        if (requestId != item.ReviewRequestId)
            throw NotFound();
        return await queries.DetailAsync(item, ct) ?? throw Stale();
    }

    private static UseCaseException NotFound() => new(404, "content.not_found", "Course review not found.");

    private static UseCaseException Stale() => new(409, "content.stale_revision", "Refresh the review queue.");

    private static void RequireReview(Actor actor)
    {
        if (!actor.Has(Permissions.AdminAccess) || !actor.Has(Permissions.Review))
            throw new UseCaseException(403, "access.denied", "Permission denied.");
    }
}
