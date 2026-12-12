namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record ReviewLessonFixture(
    QaCourse Course,
    Guid? OriginalRequestId,
    Guid? OriginalDraftRevision,
    string Summary,
    string Objective,
    string[] LessonKeys,
    string[] LessonTitles
);
