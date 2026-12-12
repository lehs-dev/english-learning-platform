namespace EStudy.Domain.Learning;

public sealed class CompletionScore
{
    internal CompletionScore(
        decimal earnedPoints,
        decimal maxPoints,
        decimal? scorePercent,
        bool? passed
    )
    {
        EarnedPoints = earnedPoints;
        MaxPoints = maxPoints;
        ScorePercent = scorePercent;
        Passed = passed;
    }

    public decimal EarnedPoints { get; }
    public decimal MaxPoints { get; }
    public decimal? ScorePercent { get; }
    public bool? Passed { get; }
}
