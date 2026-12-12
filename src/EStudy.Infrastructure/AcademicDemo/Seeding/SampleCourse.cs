using EStudy.Domain.Content;

namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record SampleCourse(
    string Key,
    string Title,
    ProficiencyLevel Level,
    int TeacherIndex,
    PublicationStatus Status,
    string[] Sources
);
