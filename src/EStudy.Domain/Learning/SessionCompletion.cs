namespace EStudy.Domain.Learning;

// One immutable result and completion fact per session. The root supplies
// the pinned enrollment, lesson, mode, threshold and completion time.
public sealed class SessionCompletion
{
    private SessionCompletion() { }

    internal SessionCompletion(
        Guid sessionId,
        string requestKey,
        Guid expectedRevision,
        CompletionScore score
    )
    {
        SessionId = sessionId;
        RequestKey = requestKey;
        ExpectedRevision = expectedRevision;
        EarnedPoints = score.EarnedPoints;
        MaxPoints = score.MaxPoints;
        ScorePercent = score.ScorePercent;
        Passed = score.Passed;
    }

    public Guid SessionId { get; private set; }
    public string RequestKey { get; private set; } = null!;
    public Guid ExpectedRevision { get; private set; }
    public decimal EarnedPoints { get; private set; }
    public decimal MaxPoints { get; private set; }
    public decimal? ScorePercent { get; private set; }
    public bool? Passed { get; private set; }
}
