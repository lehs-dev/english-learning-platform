namespace EStudy.Application.Content.Materials;

public sealed record LessonPractice(
    int Count,
    bool Scored,
    PracticeSample? Sample
);
