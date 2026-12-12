namespace EStudy.Application.Governance;

// Only the owning learner receives this DTO; public projection is aggregate-only.
public sealed record OwnCourseReviewDto(
    Guid Id,
    Guid CourseId,
    int Rating,
    string? Body,
    Guid Revision,
    DateTimeOffset UpdatedAt
);
