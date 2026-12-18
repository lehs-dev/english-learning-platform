namespace EStudy.Application.Learning.Knowledge;

public sealed record KnowledgeUnit(
    long Id,
    string Label,
    string Kind,
    long? PrerequisiteId,
    int Lessons,
    int Assessable
);
