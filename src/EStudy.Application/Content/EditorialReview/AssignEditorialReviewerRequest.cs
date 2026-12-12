namespace EStudy.Application.Content.EditorialReview;

public sealed record AssignEditorialReviewerRequest(
    Guid CourseRevision,
    Guid ReviewRequestId,
    Guid? AssignmentRevision,
    Guid ReviewerId,
    string? Reason
);
