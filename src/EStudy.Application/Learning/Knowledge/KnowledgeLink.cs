namespace EStudy.Application.Learning.Knowledge;

public sealed record KnowledgeLink(
    long BlockId,
    int Position,
    long UnitId,
    string Mode,
    string Relation,
    string? ErrorPattern
);
