namespace EStudy.Application.SelfStudy;

public sealed record StudyCompletionFact(
    string CompletionKey,
    string Module,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    long PausedMilliseconds
);
