namespace EStudy.Application.Learning.Knowledge;

public sealed record CheckStats(
    int Units,
    int Evaluated,
    int Graded,
    int Correct,
    int Lessons,
    int TestedUnits,
    int Missing
);
