using EStudy.Application.Identity;

namespace EStudy.Application.Content.EditorialReview;

public interface IEditorialAssignments
{
    Task<Guid> AssignAsync(
        Actor actor,
        Guid versionId,
        AssignEditorialReviewerRequest input,
        CancellationToken ct
    );
}
