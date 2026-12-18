using EStudy.Application.Catalog;

internal sealed record ClassroomFixture(
    long ClassId,
    long LessonId,
    LessonDraft Draft,
    long SecondVersionId,
    long AttemptId
);
