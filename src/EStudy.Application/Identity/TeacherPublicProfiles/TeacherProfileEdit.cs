namespace EStudy.Application.Identity;

public sealed record TeacherProfileEdit(
    Guid ExpectedAccountId,
    Guid? ExpectedRevision,
    string? DisplayName,
    string? Introduction,
    string? Specialties,
    string? Experience,
    IReadOnlyList<string>? Levels,
    string? Qualifications = null
);
