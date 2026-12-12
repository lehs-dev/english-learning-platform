namespace EStudy.Infrastructure.SelfStudy.Dashboard;

internal sealed record StudyCompletionFact(
    string CompletionKey,
    string Module,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    long PausedMilliseconds
);
