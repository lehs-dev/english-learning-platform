namespace EStudy.Application.Learning.Knowledge;

public sealed record Assessment(
    CheckStats Stats,
    bool Enough,
    List<CheckPaper> Papers
);
