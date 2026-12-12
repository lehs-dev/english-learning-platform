namespace EStudy.Application.Identity;

public sealed record TeacherApplicationDto(
    Guid Id,
    Guid Revision,
    Guid? PreviousApplicationId,
    string Status,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? DecidedAt,
    string? DecisionReason,
    string FullName,
    string Bio,
    string TeachingExperience,
    string Motivation,
    string QualificationSummary
);
