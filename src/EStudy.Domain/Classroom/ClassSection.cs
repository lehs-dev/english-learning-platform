using EStudy.Domain.Common;

namespace EStudy.Domain.Classroom;

public sealed class ClassSection
{
    private ClassSection() { }

    public Guid SectionKey { get; private set; }
    public long ClassId { get; private set; }
    public string Title { get; private set; } = null!;
    public int SortNo { get; private set; }

    internal static ClassSection Create(long classId, string title, int sortNo)
    {
        if (
            string.IsNullOrWhiteSpace(title)
            || title.Trim().Length > 180
            || sortNo <= 0
        )
            throw new DomainException(
                "class.invalid_section",
                "A section requires a title and positive position."
            );
        return new ClassSection
        {
            SectionKey = Guid.NewGuid(),
            ClassId = classId,
            Title = title.Trim(),
            SortNo = sortNo,
        };
    }
}
