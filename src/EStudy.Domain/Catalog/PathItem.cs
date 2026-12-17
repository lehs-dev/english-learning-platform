using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class PathItem
{
    private PathItem() { }

    public long GroupId { get; private set; }
    public long LessonId { get; private set; }
    public string Module { get; private set; } = null!;
    public int SortNo { get; private set; }
    public short? DayHint { get; private set; }

    internal static PathItem Create(
        long groupId,
        Lesson lesson,
        int position,
        short? dayHint
    )
    {
        if (position <= 0 || dayHint <= 0)
            throw new DomainException(
                "catalog.invalid_path_position",
                "Path positions and suggested days are positive."
            );
        return new PathItem
        {
            GroupId = groupId,
            LessonId = lesson.Id,
            Module = lesson.Module,
            SortNo = position,
            DayHint = dayHint,
        };
    }
}
