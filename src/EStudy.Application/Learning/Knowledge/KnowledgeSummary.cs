namespace EStudy.Application.Learning.Knowledge;

public sealed record KnowledgeSummary(
    long UnitId,
    string Label,
    string Skill,
    string Stage,
    int Correct,
    int Misses,
    int DistinctDays,
    DateOnly NextReview,
    DateOnly LastSeen,
    string LastOutcome
);
