using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

public sealed class PublicationWindow
{
    private PublicationWindow() { }

    public static PublicationWindow Open(
        Guid id,
        CourseVersion version,
        Guid publisher,
        DateTimeOffset now
    )
    {
        if (
            id == Guid.Empty
            || publisher == Guid.Empty
            || version.Status != PublicationStatus.Published
            || version.PublishedAt != now
        )
            throw new DomainException(
                "content.invalid_publication",
                "Publication requires a published version and its publisher."
            );

        return new PublicationWindow
        {
            Id = id,
            CourseId = version.CourseId,
            CourseVersionId = version.Id,
            PublisherId = publisher,
            PublishedAt = now,
            Provenance = PublicationProvenance.Tracked,
        };
    }

    public Guid Id { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public Guid? PublisherId { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public PublicationProvenance Provenance { get; private set; }

    public void End(DateTimeOffset now)
    {
        if (
            EndedAt.HasValue
            || (PublishedAt is { } publishedAt && now < publishedAt)
        )
            throw new DomainException(
                "content.invalid_publication",
                "Publication cannot end at this time."
            );
        EndedAt = now;
    }
}
