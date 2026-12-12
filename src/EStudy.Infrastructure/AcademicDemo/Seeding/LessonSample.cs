namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record LessonSample(
    string Note,
    string[][] Examples,
    DemoQuizQuestion[] Questions
);
