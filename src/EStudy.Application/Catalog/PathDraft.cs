namespace EStudy.Application.Catalog;

public sealed record PathDraft(
    string Code,
    string Title,
    string Kind,
    byte MinLevel,
    byte MaxLevel,
    IReadOnlyList<PathGroupDraft> Groups,
    long? TopicId = null,
    long? ExtendsPathId = null,
    string? Accent = null
);
