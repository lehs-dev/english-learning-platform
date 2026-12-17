namespace EStudy.Application.Classroom;

public sealed record TeacherCard(
    Guid TeacherId,
    string DisplayName,
    string? AvatarUrl,
    string Education,
    string? Bio,
    int OpenClasses
);
