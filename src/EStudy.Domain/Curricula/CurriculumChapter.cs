namespace EStudy.Domain.Curricula;

public sealed class CurriculumChapter
{
    private readonly List<CurriculumItem> _items = [];

    private CurriculumChapter() { }

    internal CurriculumChapter(
        Guid id,
        Guid curriculumVersionId,
        Guid logicalId,
        string title,
        int position
    )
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

    internal void AddItem(
        Guid id,
        Guid logicalId,
        CurriculumResource resource
    ) =>
        _items.Add(
            new CurriculumItem(
                id,
                CurriculumVersionId,
                Id,
                logicalId,
                _items.Count + 1,
                resource
            )
        );
}
