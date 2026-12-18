namespace EStudy.Domain.Learning.Attempts;

public sealed record AttemptEvaluation(
    int RequiredCount,
    int DoneCount,
    bool CanComplete,
    decimal? ScorePct,
    bool IsPerfect
);
