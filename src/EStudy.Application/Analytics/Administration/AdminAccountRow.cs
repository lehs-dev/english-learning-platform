namespace EStudy.Application.Analytics.Administration;

public sealed record AdminAccountRow(
    Guid Id,
    string? Email,
    string? Name,
    string Kind,
    bool IsSuspended,
    Guid Revision,
    string ActivationState,
    DateTimeOffset? CreatedAt,
    int AccessFailedCount,
    bool IsLocked,
    bool TeacherLinkUnavailable,
    bool CanCreateCourses
);
