using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public sealed record StudySessionResponse(
    Guid Id,
    string ActivityId,
    string CompletionKey,
    string Module,
    string Mode,
    string Title,
    string? Level,
    string Intent,
    int Index,
    string Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    bool IsRetry,
    DateTimeOffset? PausedAt,
    Guid Revision,
    long? DurationSeconds,
    StudyScore Result,
    IReadOnlyDictionary<string, StudyAnswer> Answers,
    IReadOnlyDictionary<string, string> Drafts,
    IReadOnlyDictionary<string, bool> Hints,
    IReadOnlyList<StudyQuestion> Items
) : IStudyHistoryEntry;
