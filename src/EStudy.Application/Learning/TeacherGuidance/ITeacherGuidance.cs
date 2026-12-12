namespace EStudy.Application.Learning;

public interface ITeacherGuidance
{
    Task<GuidedPage<OfferingView>> OwnOfferingsAsync(
        int page,
        CancellationToken ct
    );
    Task<OfferingView> SaveOfferingAsync(
        Guid? id,
        OfferingInput input,
        CancellationToken ct
    );
    Task<GuidedPage<PublicOffering>> PublicOfferingsAsync(
        Guid profileId,
        int page,
        CancellationToken ct
    );
    Task<GuidedPage<TransferChoice>> TransferChoicesAsync(
        Guid relationshipId,
        int page,
        CancellationToken ct
    );
    Task<GuidedJoinReceipt> JoinAsync(
        Guid offeringId,
        GuidedJoinInput input,
        CancellationToken ct
    );
    Task<GuidedPage<GuidedRelationshipView>> LearnerRelationshipsAsync(
        int page,
        CancellationToken ct
    );
    Task<GuidedPage<GuidedRelationshipView>> TeacherRelationshipsAsync(
        int page,
        CancellationToken ct
    );
    Task<ScopedTeacherProgress> TeacherProgressAsync(
        Guid id,
        int page,
        CancellationToken ct
    );
    Task<GuidedPage<AssignmentView>> AssignmentsAsync(
        Guid relationshipId,
        int page,
        bool teacher,
        CancellationToken ct
    );
    Task<AssignmentView> AssignAsync(
        Guid relationshipId,
        AssignmentInput input,
        CancellationToken ct
    );
    Task<AssignmentView> ChangeAssignmentAsync(
        Guid relationshipId,
        Guid assignmentId,
        AssignmentChangeInput input,
        bool feedback,
        CancellationToken ct
    );
    Task<GuidedRelationshipView> EndAsync(
        Guid id,
        GuidedEndInput input,
        bool teacher,
        CancellationToken ct
    );
}
