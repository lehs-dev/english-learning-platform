using EStudy.Application.Common;

namespace EStudy.Application.Learning;

public sealed record OfferingInput(Guid ExpectedAccountId, Guid CourseId, Guid? ExpectedRevision, bool Open, int? Capacity);
public sealed record OfferingView(Guid Id, Guid CourseId, string Title, string Level, Guid Revision, bool Open, int? Capacity,
    int ActiveRelationships, Guid? ActiveVersionId);
public sealed record PublicOffering(Guid Id, Guid ProfileId, string Title, string Level, Guid CourseVersionId, Guid Revision, bool HasSeat);
public sealed record GuidedJoinInput(Guid ExpectedAccountId, Guid ExpectedCourseVersionId, Guid ExpectedOfferingRevision,
    Guid RequestId, bool Consent, string? SharingPolicyVersion, string? Alias,
    Guid? PreviousRelationshipId = null, Guid? ExpectedPreviousRevision = null);
public sealed record TransferChoice(Guid Id, string TeacherName, string CourseTitle, Guid CourseVersionId, Guid Revision, bool HasSeat);
public sealed record GuidedJoinReceipt(Guid RelationshipId, Guid EnrollmentId, Guid CourseVersionId);
public sealed record GuidedRelationshipView(Guid Id, Guid EnrollmentId, Guid CourseVersionId, string CourseTitle, string TeacherName,
    string Alias, string SharingPolicyVersion, DateTimeOffset ActivatedAt, Guid Revision, string Status, DateTimeOffset? EndedAt,
    string? EndReason, IReadOnlyList<GuidedLesson> Lessons);
public sealed record GuidedLesson(Guid Id, string Title);
public sealed record ScopedLessonProgress(Guid LessonId, string Title, bool Completed, bool? Passed, decimal? BestScorePercent,
    DateTimeOffset? LastStudiedAt, long ActiveSeconds);
public sealed record ScopedTeacherProgress(Guid RelationshipId, string Alias, string CourseTitle,
    GuidedPage<ScopedLessonProgress> Lessons);
public sealed record GuidedEndInput(Guid ExpectedAccountId, Guid ExpectedRevision, string? Reason);
public sealed record GuidedPage<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
public sealed record AssignmentInput(Guid ExpectedAccountId, Guid ExpectedRelationshipRevision, Guid RequestId,
    Guid LessonId, string? Instructions, DateTimeOffset? DueAt, bool RequirePass = false,
    Guid? PreviousAssignmentId = null, Guid? ExpectedPreviousRevision = null);
public sealed record AssignmentChangeInput(Guid ExpectedAccountId, Guid ExpectedRevision, string? Text);
public sealed record AssignmentView(Guid Id, Guid RelationshipId, Guid LessonId, string LessonTitle,
    string Instructions, DateTimeOffset AssignedAt, DateTimeOffset? DueAt, bool RequirePass, Guid Revision,
    Guid? PreviousAssignmentId, string Status, DateTimeOffset? CompletedAt, Guid? CompletionSessionId,
    DateTimeOffset? CancelledAt, string? CancelReason, string? Feedback, DateTimeOffset? FeedbackAt, bool Available);
public interface ITeacherGuidance
{
    Task<GuidedPage<OfferingView>> OwnOfferingsAsync(int page, CancellationToken ct);
    Task<OfferingView> SaveOfferingAsync(Guid? id, OfferingInput input, CancellationToken ct);
    Task<GuidedPage<PublicOffering>> PublicOfferingsAsync(Guid profileId, int page, CancellationToken ct);
    Task<GuidedPage<TransferChoice>> TransferChoicesAsync(Guid relationshipId, int page, CancellationToken ct);
    Task<GuidedJoinReceipt> JoinAsync(Guid offeringId, GuidedJoinInput input, CancellationToken ct);
    Task<GuidedPage<GuidedRelationshipView>> LearnerRelationshipsAsync(int page, CancellationToken ct);
    Task<GuidedPage<GuidedRelationshipView>> TeacherRelationshipsAsync(int page, CancellationToken ct);
    Task<ScopedTeacherProgress> TeacherProgressAsync(Guid id, int page, CancellationToken ct);
    Task<GuidedPage<AssignmentView>> AssignmentsAsync(Guid relationshipId, int page, bool teacher, CancellationToken ct);
    Task<AssignmentView> AssignAsync(Guid relationshipId, AssignmentInput input, CancellationToken ct);
    Task<AssignmentView> ChangeAssignmentAsync(Guid relationshipId, Guid assignmentId, AssignmentChangeInput input, bool feedback, CancellationToken ct);
    Task<GuidedRelationshipView> EndAsync(Guid id, GuidedEndInput input, bool teacher, CancellationToken ct);
}

public sealed class TeacherGuidanceUseCases(ITeacherGuidance store)
{
    public Task<GuidedPage<OfferingView>> OwnOfferingsAsync(int page, CancellationToken ct) => store.OwnOfferingsAsync(Page(page), ct);
    public Task<OfferingView> SaveOfferingAsync(Guid? id, OfferingInput input, CancellationToken ct)
    {
        if (input.CourseId == Guid.Empty || input.Capacity is <= 0 || id.HasValue != input.ExpectedRevision.HasValue)
            throw new UseCaseException(400, "guided.invalid_offering", "Valid course, capacity and revision required.");
        return store.SaveOfferingAsync(id, input, ct);
    }
    public Task<GuidedPage<PublicOffering>> PublicOfferingsAsync(Guid profileId, int page, CancellationToken ct) =>
        store.PublicOfferingsAsync(profileId, Page(page), ct);
    public Task<GuidedPage<TransferChoice>> TransferChoicesAsync(Guid id, int page, CancellationToken ct) => store.TransferChoicesAsync(id, Page(page), ct);
    public Task<GuidedJoinReceipt> JoinAsync(Guid id, GuidedJoinInput input, CancellationToken ct)
    {
        if (!input.Consent || input.SharingPolicyVersion != EStudy.Domain.Learning.LearningRelationship.SharingPolicy ||
            input.RequestId == Guid.Empty || input.ExpectedCourseVersionId == Guid.Empty || input.ExpectedOfferingRevision == Guid.Empty ||
            input.PreviousRelationshipId.HasValue != input.ExpectedPreviousRevision.HasValue ||
            input.PreviousRelationshipId == Guid.Empty || input.ExpectedPreviousRevision == Guid.Empty)
            throw new UseCaseException(400, "guided.consent_required", "Explicit current sharing consent and expected offering/version required.");
        string alias;
        try
        {
            alias = EStudy.Domain.Learning.LearningRelationship.ValidateAlias(input.Alias);
        }
        catch (EStudy.Domain.Common.DomainException ex) { throw new UseCaseException(400, ex.Code, ex.Message); }
        return store.JoinAsync(id, input with { Alias = alias }, ct);
    }
    public Task<GuidedPage<GuidedRelationshipView>> LearnerRelationshipsAsync(int page, CancellationToken ct) =>
        store.LearnerRelationshipsAsync(Page(page), ct);
    public Task<GuidedPage<GuidedRelationshipView>> TeacherRelationshipsAsync(int page, CancellationToken ct) =>
        store.TeacherRelationshipsAsync(Page(page), ct);
    public Task<ScopedTeacherProgress> TeacherProgressAsync(Guid id, int page, CancellationToken ct) =>
        store.TeacherProgressAsync(id, Page(page), ct);
    public Task<GuidedRelationshipView> EndAsync(Guid id, GuidedEndInput input, bool teacher, CancellationToken ct) =>
        store.EndAsync(id, input, teacher, ct);
    public Task<GuidedPage<AssignmentView>> AssignmentsAsync(Guid id, int page, bool teacher, CancellationToken ct) =>
        store.AssignmentsAsync(id, Page(page), teacher, ct);
    public Task<AssignmentView> AssignAsync(Guid id, AssignmentInput input, CancellationToken ct)
    {
        if (input.RequestId == Guid.Empty || input.LessonId == Guid.Empty || input.ExpectedRelationshipRevision == Guid.Empty ||
            input.PreviousAssignmentId.HasValue != input.ExpectedPreviousRevision.HasValue ||
            input.PreviousAssignmentId == Guid.Empty || input.ExpectedPreviousRevision == Guid.Empty ||
            input.Instructions?.Trim().Length is not (>= 1 and <= 2000))
            throw new UseCaseException(400, "guided.invalid_assignment", "Valid assignment, request and revision required.");
        return store.AssignAsync(id, input, ct);
    }
    public Task<AssignmentView> ChangeAssignmentAsync(Guid relationshipId, Guid assignmentId, AssignmentChangeInput input, bool feedback, CancellationToken ct)
    {
        if (input.ExpectedRevision == Guid.Empty || (feedback ? input.Text?.Trim().Length is not (>= 1 and <= 1000) : input.Text?.Trim().Length > 500))
            throw new UseCaseException(400, "guided.invalid_assignment", "Valid revision and note required.");
        return store.ChangeAssignmentAsync(relationshipId, assignmentId, input, feedback, ct);
    }
    private static int Page(int page) => page is >= 1 and <= 10000 ? page :
        throw new UseCaseException(400, "guided.invalid_page", "Invalid page.");
}
