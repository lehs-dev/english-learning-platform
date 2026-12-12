namespace EStudy.Application.Content.EditorialReview;

public interface IEditorialAssignmentPersistence
{
    Task<bool> TryCommitAsync(
        EditorialAssignmentAudit audit,
        CancellationToken ct
    );
}
