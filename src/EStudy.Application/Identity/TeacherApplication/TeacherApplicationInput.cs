namespace EStudy.Application.Identity;

public sealed record TeacherApplicationInput(
    Guid ExpectedAccountId,
    Guid RequestId,
    Guid? PreviousApplicationId,
    Guid? PreviousRevision,
    string? FullName,
    string? Bio,
    string? TeachingExperience,
    string? Motivation,
    string? QualificationSummary
);
