namespace EStudy.Application.Catalog;

public sealed record PathGroupDraft(
    string Title,
    IReadOnlyList<PathItemDraft> Items,
    byte? Cefr = null,
    long? TopicId = null,
    string? Skill = null
);
