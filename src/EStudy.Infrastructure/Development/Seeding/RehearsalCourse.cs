using EStudy.Domain.Content;

namespace EStudy.Infrastructure.Development.Seeding;

internal sealed record RehearsalCourse(
    string Key,
    Guid Author,
    string Title,
    ProficiencyLevel Level,
    string Summary,
    string Objective,
    string Chapter,
    PublicationStatus Status,
    RehearsalLesson[] Lessons,
    Guid? Learner = null,
    string? ReviewNote = null
);
