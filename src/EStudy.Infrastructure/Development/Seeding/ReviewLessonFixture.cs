namespace EStudy.Infrastructure.Development.Seeding;

internal sealed record ReviewLessonFixture(
    QaCourse Course,
    Guid? OriginalRequestId,
    Guid? OriginalDraftRevision,
    string Summary,
    string Objective,
    string[] LessonKeys,
    string[] LessonTitles
);
