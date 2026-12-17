using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class Topic
{
    private Topic() { }

    public long Id { get; private set; }
    public long? ParentId { get; private set; }
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public short SortNo { get; private set; }

    public static Topic Create(
        string slug,
        string name,
        short position,
        long? parentId = null
    )
    {
        if (
            position <= 0
            || parentId <= 0
            || slug is null
            || slug.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
        )
            throw new DomainException(
                "catalog.invalid_topic",
                "Use a slug and a positive sort position."
            );
        return new Topic
        {
            Slug = CatalogRules.Required(slug, 100, "Slug"),
            Name = CatalogRules.Required(name, 140, "Topic"),
            SortNo = position,
            ParentId = parentId,
        };
    }

    public void Move(
        long? parentId,
        short position,
        IReadOnlyDictionary<long, long?> parents
    )
    {
        if (position <= 0 || parentId <= 0)
            throw new DomainException(
                "catalog.invalid_topic",
                "Invalid topic placement."
            );
        var seen = new HashSet<long> { Id };
        for (var cursor = parentId; cursor.HasValue; )
        {
            if (
                !seen.Add(cursor.Value)
                || !parents.TryGetValue(cursor.Value, out cursor)
            )
                throw new DomainException(
                    "catalog.invalid_parent",
                    "A topic requires an existing parent without a cycle."
                );
        }
        ParentId = parentId;
        SortNo = position;
    }
}
