using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class PathGroup
{
    private PathGroup() { }

    public long Id { get; private set; }
    public long PathId { get; private set; }
    public int SortNo { get; private set; }
    public string Title { get; private set; } = null!;
    public byte? Cefr { get; private set; }
    public long? TopicId { get; private set; }
    public string? Skill { get; private set; }

    internal static PathGroup Create(
        long pathId,
        int sortNo,
        string title,
        byte? cefr,
        long? topicId,
        string? skill
    )
    {
        if (
            sortNo <= 0
            || cefr is < 1 or > 6
            || topicId <= 0
            || skill
                is not (
                    null
                    or "Typing"
                    or "Vocabulary"
                    or "Grammar"
                    or "Pronunciation"
                    or "Reading"
                    or "Video"
                    or "Mixed"
                )
        )
            throw new DomainException(
                "catalog.invalid_group",
                "Invalid path group."
            );
        return new PathGroup
        {
            PathId = pathId,
            SortNo = sortNo,
            Title = CatalogRules.Required(title, 180, "Group title"),
            Cefr = cefr,
            TopicId = topicId,
            Skill = skill,
        };
    }
}
