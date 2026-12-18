namespace EStudy.Domain.Learning.Knowledge;

public sealed record KnowledgeFact(
    string Outcome,
    DateOnly StudyDate,
    long? LessonId
);
