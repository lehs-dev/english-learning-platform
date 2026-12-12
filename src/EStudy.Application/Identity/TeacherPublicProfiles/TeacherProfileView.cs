namespace EStudy.Application.Identity;

public sealed record TeacherProfileView(
    Guid Id,
    Guid Revision,
    string Status,
    string DisplayName,
    string Introduction,
    string Specialties,
    string Experience,
    IReadOnlyList<string> Levels,
    string? ReviewReason,
    bool Visible,
    PublicTeacherProfile? Approved,
    string? Qualifications = null,
    bool HasAvatar = false
);
