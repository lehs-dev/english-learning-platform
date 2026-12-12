namespace EStudy.Application.Learning;

public sealed record GuidedJoinReceipt(
    Guid RelationshipId,
    Guid EnrollmentId,
    Guid CourseVersionId
);
