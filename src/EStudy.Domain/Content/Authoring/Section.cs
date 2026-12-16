using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

public sealed class Section
{
    public const string DefaultTitle = "Bài học";
    private readonly List<Lesson> _lessons = [];

    private Section() { }

    internal Section(
        Guid id,
        string title,
        string? objective,
        int position,
        bool isDefault,
        Guid? inheritedLogicalId = null
    )
    {
        Id = id;
        LogicalId = inheritedLogicalId ?? id;
        Title = title;
        Objective = objective;
        Position = position;
        IsDefault = isDefault;
    }

    public Guid Id { get; private set; }
    public Guid? LogicalId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Objective { get; private set; }
    public int Position { get; private set; }
    public bool IsDefault { get; private set; }
    public IReadOnlyList<Lesson> Lessons => _lessons.AsReadOnly();

    internal void Rename(string title, string? objective)
    {
        Title = title;
        Objective = objective;
    }

    internal void SetPosition(int position) => Position = position;

    internal void AddLesson(Lesson lesson) => _lessons.Add(lesson);

    internal Section CopyForDraft(IReadOnlyDictionary<Guid, Guid> ids)
    {
        var copy = new Section(
            ids[Id],
            Title,
            Objective,
            Position,
            IsDefault,
            LogicalId
        );
        foreach (var lesson in _lessons.OrderBy(lesson => lesson.Position))
            copy.AddLesson(lesson.CopyForDraft(copy.Id, ids));
        return copy;
    }

    internal void RemoveLesson(Lesson lesson)
    {
        _lessons.Remove(lesson);
        SortByPosition();
        Renumber();
    }

    internal void Reorder(IEnumerable<Lesson> ordered)
    {
        _lessons.Clear();
        _lessons.AddRange(ordered);
        Renumber();
    }

    internal int InsertionPosition(Lesson lesson, int? requested)
    {
        var last = lesson.SectionId == Id ? _lessons.Count : _lessons.Count + 1;
        if (
            requested.HasValue
            && (requested.Value < 1 || requested.Value > last)
        )
            throw new DomainException(
                "content.invalid_position",
                "Position is out of range."
            );
        return requested ?? last;
    }

    internal void MoveLessonTo(Lesson lesson, Section target, int position)
    {
        // EF can materialize lessons in key order. Preserve the relative order of the others.
        _lessons.Remove(lesson);
        if (this != target)
        {
            SortByPosition();
            Renumber();
        }
        target.SortByPosition();
        lesson.Relocate(target.Id, position);
        target._lessons.Insert(position - 1, lesson);
        target.Renumber();
    }

    private void SortByPosition() =>
        _lessons.Sort((left, right) => left.Position.CompareTo(right.Position));

    private void Renumber()
    {
        for (var i = 0; i < _lessons.Count; i++)
            _lessons[i].SetPosition(i + 1);
    }
}
