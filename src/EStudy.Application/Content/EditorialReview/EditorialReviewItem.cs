namespace EStudy.Application.Content;

public sealed record EditorialReviewItem(
    Guid CourseVersionId,
    Guid CourseId,
    int VersionNumber,
    string Title,
    string Level,
    string Status,
    Guid Revision,
    Guid? ReviewRequestId,
    int? Round,
    string Provenance,
    Guid? AssignedReviewerId = null,
    Guid? AssignmentRevision = null,
    string? TeacherName = null
);
