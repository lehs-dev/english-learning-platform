using EStudy.Application.Common;

namespace EStudy.Application.Learning;

public sealed class TeacherGuidanceService(
    TeacherOfferingService offerings,
    GuidedRelationshipService relationships,
    TeacherAssignmentService assignments
)
{
    public Task<GuidedPage<OfferingView>> OwnOfferingsAsync(
        int page,
        CancellationToken ct
    ) => offerings.OwnOfferingsAsync(Page(page), ct);

    public Task<OfferingView> SaveOfferingAsync(
        Guid? id,
        OfferingInput input,
        CancellationToken ct
    )
    {
        if (
            input.CourseId == Guid.Empty
            || input.Capacity is <= 0
            || id.HasValue != input.ExpectedRevision.HasValue
        )
            throw new UseCaseException(
                400,
                "guided.invalid_offering",
                "Valid course, capacity and revision required."
            );
        return offerings.SaveOfferingAsync(id, input, ct);
    }

    public Task<GuidedPage<PublicOffering>> PublicOfferingsAsync(
        Guid profileId,
        int page,
        CancellationToken ct
    ) => offerings.PublicOfferingsAsync(profileId, Page(page), ct);

    public Task<GuidedPage<TransferChoice>> TransferChoicesAsync(
        Guid id,
        int page,
        CancellationToken ct
    ) => relationships.TransferChoicesAsync(id, Page(page), ct);

    public Task<GuidedJoinReceipt> JoinAsync(
        Guid id,
        GuidedJoinInput input,
        CancellationToken ct
    )
    {
        if (
            !input.Consent
            || input.SharingPolicyVersion
                != EStudy.Domain.Learning.LearningRelationship.SharingPolicy
            || input.RequestId == Guid.Empty
            || input.ExpectedCourseVersionId == Guid.Empty
            || input.ExpectedOfferingRevision == Guid.Empty
            || input.PreviousRelationshipId.HasValue
                != input.ExpectedPreviousRevision.HasValue
            || input.PreviousRelationshipId == Guid.Empty
            || input.ExpectedPreviousRevision == Guid.Empty
        )
            throw new UseCaseException(
                400,
                "guided.consent_required",
                "Explicit current sharing consent and expected offering/version required."
            );
        string alias;
        try
        {
            alias = EStudy.Domain.Learning.LearningRelationship.ValidateAlias(
                input.Alias
            );
        }
        catch (EStudy.Domain.Common.DomainException ex)
        {
            throw new UseCaseException(400, ex.Code, ex.Message);
        }
        return relationships.JoinAsync(id, input with { Alias = alias }, ct);
    }

    public Task<GuidedPage<GuidedRelationshipView>> LearnerRelationshipsAsync(
        int page,
        CancellationToken ct
    ) => relationships.LearnerRelationshipsAsync(Page(page), ct);

    public Task<GuidedPage<GuidedRelationshipView>> TeacherRelationshipsAsync(
        int page,
        CancellationToken ct
    ) => relationships.TeacherRelationshipsAsync(Page(page), ct);

    public Task<ScopedTeacherProgress> TeacherProgressAsync(
        Guid id,
        int page,
        CancellationToken ct
    ) => relationships.TeacherProgressAsync(id, Page(page), ct);

    public Task<GuidedRelationshipView> EndAsync(
        Guid id,
        GuidedEndInput input,
        bool teacher,
        CancellationToken ct
    ) => relationships.EndAsync(id, input, teacher, ct);

    public Task<GuidedPage<AssignmentView>> AssignmentsAsync(
        Guid id,
        int page,
        bool teacher,
        CancellationToken ct
    ) => assignments.AssignmentsAsync(id, Page(page), teacher, ct);

    public Task<AssignmentView> AssignAsync(
        Guid id,
        AssignmentInput input,
        CancellationToken ct
    )
    {
        if (
            input.RequestId == Guid.Empty
            || input.LessonId == Guid.Empty
            || input.ExpectedRelationshipRevision == Guid.Empty
            || input.PreviousAssignmentId.HasValue
                != input.ExpectedPreviousRevision.HasValue
            || input.PreviousAssignmentId == Guid.Empty
            || input.ExpectedPreviousRevision == Guid.Empty
            || input.Instructions?.Trim().Length is not (>= 1 and <= 2000)
        )
            throw new UseCaseException(
                400,
                "guided.invalid_assignment",
                "Valid assignment, request and revision required."
            );
        return assignments.AssignAsync(id, input, ct);
    }

    public Task<AssignmentView> ChangeAssignmentAsync(
        Guid relationshipId,
        Guid assignmentId,
        AssignmentChangeInput input,
        bool feedback,
        CancellationToken ct
    )
    {
        if (
            input.ExpectedRevision == Guid.Empty
            || (
                feedback
                    ? input.Text?.Trim().Length is not (>= 1 and <= 1000)
                    : input.Text?.Trim().Length > 500
            )
        )
            throw new UseCaseException(
                400,
                "guided.invalid_assignment",
                "Valid revision and note required."
            );
        return assignments.ChangeAssignmentAsync(
            relationshipId,
            assignmentId,
            input,
            feedback,
            ct
        );
    }

    private static int Page(int page) =>
        page is >= 1 and <= 10000
            ? page
            : throw new UseCaseException(
                400,
                "guided.invalid_page",
                "Invalid page."
            );
}
