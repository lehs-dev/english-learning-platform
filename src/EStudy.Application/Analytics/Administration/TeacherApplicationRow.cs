namespace EStudy.Application.Analytics.Administration;

public sealed record TeacherApplicationRow(
    Guid Id,
    string Name,
    string Bio,
    string TeachingExperience,
    string Motivation,
    string QualificationSummary,
    string Status,
    Guid Revision,
    string? DecisionReason,
    bool NeedsProvisioning
);
