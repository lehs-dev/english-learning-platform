namespace EStudy.Domain.SelfStudy;

public sealed record StudyActivityDefinition(
    string Id,
    string CompletionKey,
    string Module,
    string Title,
    string? Level,
    string Mode,
    int Version,
    StudyQuestion[] Items
);
