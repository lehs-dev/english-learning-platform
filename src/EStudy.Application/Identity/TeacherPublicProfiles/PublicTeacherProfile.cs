namespace EStudy.Application.Identity;

public sealed record PublicTeacherProfile(
    Guid Id,
    string DisplayName,
    string Introduction,
    string Specialties,
    string Experience,
    IReadOnlyList<string> Levels,
    string? Qualifications = null,
    bool HasAvatar = false
);
