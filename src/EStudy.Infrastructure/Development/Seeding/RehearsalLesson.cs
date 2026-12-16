namespace EStudy.Infrastructure.Development.Seeding;

internal sealed record RehearsalLesson(
    string Title,
    string Instruction,
    DemoQuizQuestion[] Questions
);
