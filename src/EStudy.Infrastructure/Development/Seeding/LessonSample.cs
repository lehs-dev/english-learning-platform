namespace EStudy.Infrastructure.Development.Seeding;

internal sealed record LessonSample(
    string Note,
    string[][] Examples,
    DemoQuizQuestion[] Questions
);
