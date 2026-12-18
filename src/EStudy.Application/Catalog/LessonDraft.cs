namespace EStudy.Application.Catalog;

public sealed record LessonDraft(
    string Title,
    byte Cefr,
    short Minutes,
    string CompletionRule,
    IReadOnlyList<BlockDraft> Blocks,
    IReadOnlyList<long>? TopicIds = null,
    string? SourceName = null,
    string? SourceUrl = null,
    DateTime? SourcePublishedAt = null
);
