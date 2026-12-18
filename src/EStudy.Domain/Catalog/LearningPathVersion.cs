using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class LearningPathVersion
{
    private LearningPathVersion() { }

    public long Id { get; private set; }
    public Guid PathKey { get; private set; }
    public int VersionNo { get; private set; }
    public string Code { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string Kind { get; private set; } = null!;
    public byte MinLevel { get; private set; }
    public byte MaxLevel { get; private set; }
    public long? TopicId { get; private set; }
    public long? ExtendsPathId { get; private set; }
    public string? Accent { get; private set; }
    public string State { get; private set; } = null!;
    public Guid EditorId { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static LearningPathVersion Draft(
        Guid key,
        int number,
        Guid editor,
        string code,
        string title,
        string kind,
        byte minLevel,
        byte maxLevel,
        long? topicId = null,
        long? extendsPathId = null,
        string? accent = null
    )
    {
        if (
            key == Guid.Empty
            || number <= 0
            || editor == Guid.Empty
            || minLevel is < 1 or > 6
            || maxLevel > 6
            || minLevel > maxLevel
            || kind
                is not (
                    "Level"
                    or "Topic"
                    or "Grammar"
                    or "Core"
                    or "Vocabulary"
                    or "Pronunciation"
                    or "Guided"
                )
            || (kind == "Topic" && !topicId.HasValue)
            || topicId <= 0
            || extendsPathId <= 0
            || accent is not (null or "UK" or "US")
        )
            throw new DomainException(
                "catalog.invalid_path",
                "Check the path family, kind, topic and level range."
            );
        return new LearningPathVersion
        {
            PathKey = key,
            VersionNo = number,
            EditorId = editor,
            Code = CatalogRules.Required(code, 60, "Code"),
            Title = CatalogRules.Required(title, 200, "Title"),
            Kind = kind,
            MinLevel = minLevel,
            MaxLevel = maxLevel,
            TopicId = topicId,
            ExtendsPathId = extendsPathId,
            Accent = accent,
            State = "Draft",
        };
    }

    public PathGroup AddGroup(
        int position,
        string title,
        byte? cefr = null,
        long? topicId = null,
        string? skill = null
    )
    {
        RequireDraft();
        return PathGroup.Create(Id, position, title, cefr, topicId, skill);
    }

    public PathItem AddItem(
        PathGroup group,
        Lesson lesson,
        int position,
        short? dayHint = null
    )
    {
        RequireDraft();
        if (
            group.PathId != Id
            || lesson.ClassId.HasValue
            || lesson.Visibility != "Active"
        )
            throw new DomainException(
                "catalog.invalid_path_item",
                "Add an active self-study lesson to a group in this path."
            );
        return PathItem.Create(group.Id, lesson, position, dayHint);
    }

    public void Publish(
        DateTime utc,
        IReadOnlyList<PathGroup> groups,
        IReadOnlyList<PathItem> items
    )
    {
        RequireDraft();
        if (
            utc.Kind != DateTimeKind.Utc
            || groups.Count == 0
            || groups.Any(g =>
                g.PathId != Id || !items.Any(i => i.GroupId == g.Id)
            )
            || items.Any(i =>
                i.Module == "Class" || !groups.Any(g => g.Id == i.GroupId)
            )
        )
            throw new DomainException(
                "catalog.incomplete_path",
                "A path requires groups containing self-study lessons."
            );
        State = "Live";
        PublishedAt = utc;
    }

    public void Archive()
    {
        if (State is not ("Live" or "Hidden"))
            throw new DomainException(
                "catalog.path_unpublished",
                "Only published paths may be archived."
            );
        State = "Archived";
    }

    public void Hide()
    {
        if (State != "Live")
            throw new DomainException(
                "catalog.path_not_live",
                "Only a live path can be hidden."
            );
        State = "Hidden";
    }

    private void RequireDraft()
    {
        if (State != "Draft" || PublishedAt.HasValue)
            throw new DomainException(
                "catalog.path_frozen",
                "Create another version to edit a published path."
            );
    }
}
