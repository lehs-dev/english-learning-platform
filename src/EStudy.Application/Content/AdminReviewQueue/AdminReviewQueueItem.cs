namespace EStudy.Application.Content;

public sealed record AdminReviewQueueItem(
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
