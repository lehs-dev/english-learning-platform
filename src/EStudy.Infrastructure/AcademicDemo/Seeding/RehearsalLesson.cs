namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record RehearsalLesson(
    string Title,
    string Instruction,
    DemoQuizQuestion[] Questions
);
