using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.Curricula;

public sealed class CurriculumVersion
{
    private readonly List<CurriculumChapter> _chapters = [];

    private CurriculumVersion() { }

    public Guid Id { get; private set; }
    public Guid PathId { get; private set; }
    public int Number { get; private set; }
    public string Title { get; private set; } = null!;
    public ProficiencyLevel Level { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public IReadOnlyList<CurriculumChapter> Chapters => _chapters.AsReadOnly();

    public static CurriculumVersion CreateDraft(Guid id, Guid pathId, int number, string title, ProficiencyLevel level)
    {
        if (id == Guid.Empty || pathId == Guid.Empty || id == pathId || number < 1 || !Enum.IsDefined(level))
            throw new DomainException("curriculum.invalid_version", "A path version requires distinct identities, a number and a level.");
        return new()
        {
            Id = id,
            PathId = pathId,
            Number = number,
            Title = RequireTitle(title),
            Level = level
        };
    }

    public void AddChapter(Guid id, Guid logicalId, string title)
    {
        RequireDraft();
        if (id == Guid.Empty || logicalId == Guid.Empty || _chapters.Any(chapter => chapter.Id == id || chapter.LogicalId == logicalId))
            throw new DomainException("curriculum.invalid_chapter", "Chapter identities must be present and unique in the version.");
        _chapters.Add(new CurriculumChapter(id, Id, logicalId, RequireTitle(title), _chapters.Count + 1));
    }

    public void AddItem(Guid chapterId, Guid id, Guid logicalId, CurriculumResource resource)
    {
        RequireDraft();
        ArgumentNullException.ThrowIfNull(resource);
        var chapter = _chapters.SingleOrDefault(item => item.Id == chapterId)
            ?? throw new DomainException("curriculum.chapter_not_found", "Chapter not found in this version.");
        if (id == Guid.Empty || logicalId == Guid.Empty ||
            _chapters.SelectMany(item => item.Items).Any(item => item.Id == id || item.LogicalId == logicalId))
            throw new DomainException("curriculum.invalid_item", "Item identities must be present and unique in the version.");
        chapter.AddItem(id, logicalId, resource);
    }

    public void Publish(DateTimeOffset publishedAt)
    {
        RequireDraft();
        if (_chapters.Count == 0 || _chapters.Any(chapter => chapter.Items.Count == 0))
            throw new DomainException("curriculum.empty_chapter", "A published path version requires activities in every chapter.");
        PublishedAt = publishedAt.ToUniversalTime();
    }

    private void RequireDraft()
    {
        if (PublishedAt is not null)
            throw new DomainException("curriculum.version_published", "A published curriculum version is immutable.");
    }

    private static string RequireTitle(string? title)
    {
        var trimmed = title?.Trim();
        return trimmed is { Length: >= 1 and <= 160 } ? trimmed :
            throw new DomainException("curriculum.invalid_title", "Enter a title between 1 and 160 characters.");
    }
}

public sealed class CurriculumChapter
{
    private readonly List<CurriculumItem> _items = [];

    private CurriculumChapter() { }

    internal CurriculumChapter(Guid id, Guid curriculumVersionId, Guid logicalId, string title, int position)
    {
        Id = id;
        CurriculumVersionId = curriculumVersionId;
        LogicalId = logicalId;
        Title = title;
        Position = position;
    }

    public Guid Id { get; private set; }
    public Guid CurriculumVersionId { get; private set; }
    public Guid LogicalId { get; private set; }
    public string Title { get; private set; } = null!;
    public int Position { get; private set; }
    public IReadOnlyList<CurriculumItem> Items => _items.AsReadOnly();

    internal void AddItem(Guid id, Guid logicalId, CurriculumResource resource) =>
        _items.Add(new CurriculumItem(id, CurriculumVersionId, Id, logicalId, _items.Count + 1, resource));
}

public sealed class CurriculumItem
{
    private CurriculumItem() { }

    internal CurriculumItem(Guid id, Guid curriculumVersionId, Guid chapterId, Guid logicalId, int position, CurriculumResource resource)
    {
        Id = id;
        CurriculumVersionId = curriculumVersionId;
        ChapterId = chapterId;
        LogicalId = logicalId;
        Position = position;
        Kind = resource.Kind;
        CourseVersionId = resource.CourseVersionId;
        LessonId = resource.LessonId;
        VocabularyCollectionId = resource.VocabularyCollectionId;
        VocabularyGroupId = resource.VocabularyGroupId;
    }

    public Guid Id { get; private set; }
    public Guid CurriculumVersionId { get; private set; }
    public Guid ChapterId { get; private set; }
    public Guid LogicalId { get; private set; }
    public int Position { get; private set; }
    public CurriculumResourceKind Kind { get; private set; }
    public Guid? CourseVersionId { get; private set; }
    public Guid? LessonId { get; private set; }
    public Guid? VocabularyCollectionId { get; private set; }
    public Guid? VocabularyGroupId { get; private set; }
    public CurriculumResource Resource => Kind switch
    {
        CurriculumResourceKind.SentenceLesson => CurriculumResource.SentenceLesson(CourseVersionId!.Value, LessonId!.Value),
        CurriculumResourceKind.GrammarLesson => CurriculumResource.GrammarLesson(CourseVersionId!.Value, LessonId!.Value),
        CurriculumResourceKind.VocabularyGroup => CurriculumResource.VocabularyGroup(VocabularyCollectionId!.Value, VocabularyGroupId!.Value),
        _ => throw new DomainException("curriculum.invalid_resource", "The resource kind is not supported.")
    };
}
