namespace EStudy.Application.Learning.Attempts;

public sealed record AttemptResponse(
    long AttemptId,
    long LessonId,
    long VersionId,
    string State,
    byte[] Stamp,
    int CursorNo,
    bool CanComplete,
    decimal? ScorePct,
    int XpAwarded,
    string? Feedback,
    bool? IsCorrect
)
{
    public string? Solution { get; init; }
}
