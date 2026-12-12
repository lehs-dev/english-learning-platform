using EStudy.Domain.Content;

namespace EStudy.Infrastructure.Analytics.Shared;

internal sealed class AdminCourseRow
{
    public Guid Id { get; init; }
    public Guid CourseId { get; init; }
    public Guid AuthorId { get; init; }
    public int Number { get; init; }
    public string Title { get; init; } = "";
    public string? Author { get; init; }
    public ProficiencyLevel Level { get; init; }
    public DateTimeOffset? RecordedAt { get; init; }
    public string DateKind { get; init; } = "";
    public string Status { get; init; } = "";
}
