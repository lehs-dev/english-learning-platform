namespace EStudy.Application.Learning;

public sealed record GuidedRelationshipView(
    Guid Id,
    Guid EnrollmentId,
    Guid CourseVersionId,
    string CourseTitle,
    string TeacherName,
    string Alias,
    string SharingPolicyVersion,
    DateTimeOffset ActivatedAt,
    Guid Revision,
    string Status,
    DateTimeOffset? EndedAt,
    string? EndReason,
    IReadOnlyList<GuidedLesson> Lessons
);
