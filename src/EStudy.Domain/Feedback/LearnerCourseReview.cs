using EStudy.Domain.Common;

namespace EStudy.Domain.Feedback;

// BR-049: identity belongs to a learner and a logical course, never a version.
public sealed class LearnerCourseReview
{
    private LearnerCourseReview() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid IntakeVersionId { get; private set; }
    public int Rating { get; private set; }
    public string? Body { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid Revision { get; private set; }

    public static LearnerCourseReview Create(
        Guid id,
        Guid userId,
        Guid courseId,
        int rating,
        string? body,
        Guid revision,
        DateTimeOffset now,
        Guid intakeVersionId
    )
    {
        if (
            id == Guid.Empty
            || userId == Guid.Empty
            || courseId == Guid.Empty
            || intakeVersionId == Guid.Empty
        )
            throw new DomainException(
                "reviews.invalid_id",
                "Review, learner and course identifiers are required."
            );
        var review = new LearnerCourseReview
        {
            Id = id,
            UserId = userId,
            CourseId = courseId,
            IntakeVersionId = intakeVersionId,
            CreatedAt = now.ToUniversalTime(),
        };
        review.ChangeRating(rating, body, revision, now);
        return review;
    }

    public bool Matches(int rating, string? body)
    {
        var normalized = Validate(rating, body);
        return Rating == rating
            && string.Equals(Body, normalized, StringComparison.Ordinal);
    }

    // Repeating identical content is a no-op, including the revision and timestamps.
    public bool ChangeRating(
        int rating,
        string? body,
        Guid revision,
        DateTimeOffset now
    )
    {
        var normalized = Validate(rating, body);
        if (revision == Guid.Empty || revision == Revision)
            throw new DomainException(
                "reviews.invalid_revision",
                "A new revision is required."
            );
        if (
            Rating == rating
            && string.Equals(Body, normalized, StringComparison.Ordinal)
        )
            return false;
        if (now < UpdatedAt || now < CreatedAt)
            throw new DomainException(
                "reviews.invalid_time",
                "Review time cannot move backwards."
            );
        Rating = rating;
        Body = normalized;
        Revision = revision;
        UpdatedAt = now.ToUniversalTime();
        return true;
    }

    public static string? Validate(int rating, string? body)
    {
        if (rating is < 1 or > 5)
            throw new DomainException(
                "reviews.invalid_rating",
                "Rating must be between 1 and 5."
            );
        var text = body?.Trim();
        if (text is { Length: > 2000 })
            throw new DomainException(
                "reviews.invalid_body",
                "Review must not exceed 2000 characters."
            );
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
