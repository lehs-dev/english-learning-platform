namespace EStudy.Domain.SelfStudy;

/// <summary>A data snapshot for restoring a session without replaying user actions.</summary>
public sealed record SelfStudySessionSnapshot(
    Guid Id,
    StudyActivityDefinition Activity,
    string Intent,
    DateTimeOffset StartedAt
)
{
    public int Index { get; init; }
    public string Status { get; init; } = "InProgress";
    public Dictionary<string, StudyAnswer> Answers { get; init; } = [];
    public Dictionary<string, string> Drafts { get; init; } = [];
    public Dictionary<string, bool> Hints { get; init; } = [];
    public DateTimeOffset? CompletedAt { get; init; }
    public DateTimeOffset? PausedAt { get; init; }
    public long PausedMilliseconds { get; init; }
    public bool IsRetry { get; init; }
    public Guid Revision { get; init; }
    public Guid? LastRequestKey { get; init; }
    public string? LastRequestFingerprint { get; init; }
}
