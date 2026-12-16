using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using static EStudy.Application.Content.CourseAccess;

namespace EStudy.Application.Content;

public sealed class EditorialReviewService(
    IEditorialReviewQueries queries,
    IStudioCourseQueries studioQueries
)
{
    public Task<IReadOnlyList<CourseDto>> PendingAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        RequireAdmin(actor, Permissions.Review);
        return studioQueries.PendingAsync(ct);
    }

    public async Task<EditorialReviewPage> ListAsync(
        Actor actor,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct,
        string? search = null
    )
    {
        RequireReview(actor);
        if (page < 1 || page > 1000000 || pageSize < 1 || pageSize > 50)
            throw new UseCaseException(
                400,
                "content.invalid_pagination",
                "Page must be 1–1000000 and page size 1–50."
            );
        PublicationStatus? filter = status switch
        {
            null => null,
            "InReview" => PublicationStatus.InReview,
            "Approved" => PublicationStatus.Approved,
            "ChangesRequested" => PublicationStatus.ChangesRequested,
            _ => throw new UseCaseException(
                400,
                "content.invalid_review_status",
                "Choose InReview, ChangesRequested or Approved."
            ),
        };
        if (search?.Length > 160)
            throw new UseCaseException(
                400,
                "content.invalid_search",
                "Tìm kiếm tối đa 160 ký tự."
            );
        return await queries.ListAsync(
            new EditorialReviewFilter(filter, page, pageSize, search?.Trim()),
            ct
        );
    }

    public async Task<EditorialReviewDetail> DetailAsync(
        Actor actor,
        Guid versionId,
        Guid revision,
        Guid? requestId,
        CancellationToken ct
    )
    {
        RequireReview(actor);
        var item = await queries.FindItemAsync(versionId, ct)
            ?? throw NotFound();
        if (
            item.Status == "InReview"
            && item.AssignedReviewerId is Guid id
            && id != actor.Id
            && !actor.Has(Permissions.AssignRoles)
        )
            throw new UseCaseException(
                403,
                "content.reviewer_assigned",
                "Vòng duyệt này đã có người phụ trách."
            );
        if (revision != item.Revision)
            throw Stale();
        if (requestId is null && item.ReviewRequestId.HasValue)
            throw new UseCaseException(
                400,
                "content.review_request_required",
                "Choose a review request from the queue."
            );
        if (requestId != item.ReviewRequestId)
            throw NotFound();
        return await queries.DetailAsync(item, ct) ?? throw Stale();
    }

    private static UseCaseException NotFound() =>
        new(404, "content.not_found", "Course review not found.");

    private static UseCaseException Stale() =>
        new(409, "content.stale_revision", "Refresh the review queue.");

    private static void RequireReview(Actor actor)
    {
        if (
            !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.Review)
        )
            throw new UseCaseException(
                403,
                "access.denied",
                "Permission denied."
            );
    }
}
