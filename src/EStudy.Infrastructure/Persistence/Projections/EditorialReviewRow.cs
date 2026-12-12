using EStudy.Application.Content;
using EStudy.Domain.Content;

namespace EStudy.Infrastructure.Persistence;

internal sealed class EditorialReviewRow
{
    public Guid VersionId { get; init; }
    public Guid CourseId { get; init; }
    public Guid AuthorId { get; init; }
    public string? TeacherName { get; init; }
    public int VersionNumber { get; init; }
    public required string Title { get; init; }
    public ProficiencyLevel Level { get; init; }
    public PublicationStatus Status { get; init; }
    public Guid Revision { get; init; }
    public Guid? RequestId { get; init; }
    public int? Round { get; init; }
    public Guid? AssignedReviewerId { get; init; }
    public Guid? AssignmentRevision { get; init; }

    public EditorialReviewItem ToItem() =>
        new(
            VersionId,
            CourseId,
            VersionNumber,
            Title,
            Level.ToString(),
            Status.ToString(),
            Revision,
            RequestId,
            Round,
            RequestId.HasValue ? "ReviewRequest" : "LegacyVersion",
            AssignedReviewerId,
            AssignmentRevision,
            TeacherName
        );
}
