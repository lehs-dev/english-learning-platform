using EStudy.Domain.Content;

namespace EStudy.Infrastructure.Development.Seeding;

internal sealed record SampleCourse(
    string Key,
    string Title,
    ProficiencyLevel Level,
    int TeacherIndex,
    PublicationStatus Status,
    string[] Sources
);
