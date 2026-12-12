namespace EStudy.Application.Identity.TeacherPartnership;

public sealed record TeacherCredentialSnapshot(
    Guid Id,
    string? UserName,
    bool EmailConfirmed,
    bool HasPassword,
    string? SecurityStamp
);
