namespace EStudy.Application.Site;

public sealed record TeacherDirectoryEntry(
    Guid Id,
    string Name,
    string? Introduction,
    string? Experience,
    string? Specialties,
    string? Qualifications,
    string? AvatarUrl,
    string[] Levels,
    IEnumerable<TeacherDirectoryCourse> Courses
);
