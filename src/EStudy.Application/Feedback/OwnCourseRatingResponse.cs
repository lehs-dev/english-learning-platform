namespace EStudy.Application.Feedback;

// Only the owning learner receives this DTO; public projection is aggregate-only.
public sealed record OwnCourseRatingResponse(
    Guid Id,
    Guid CourseId,
    int Rating,
    string? Body,
    Guid Revision,
    DateTimeOffset UpdatedAt
);
