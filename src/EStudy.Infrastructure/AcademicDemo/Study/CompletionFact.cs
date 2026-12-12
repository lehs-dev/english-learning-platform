namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record CompletionFact(
    string CompletionKey,
    string Module,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    long PausedMilliseconds
);
