using EStudy.Domain.Curricula;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CurriculumResourceProjection
{
    public Guid Id { get; init; }
    public Guid VersionId { get; init; }
    public Guid ChapterId { get; init; }
    public int Position { get; init; }
    public CurriculumResourceKind Kind { get; init; }
    public string? Title { get; init; }
    public bool IsCompleted { get; init; }
    public bool HasPassed { get; init; }
    public Guid? CourseVersionId { get; init; }
    public Guid? LessonId { get; init; }
    public string? VocabularyCollectionSlug { get; init; }
    public Guid? VocabularyGroupId { get; init; }
    public Guid? EnrollmentId { get; init; }
}
