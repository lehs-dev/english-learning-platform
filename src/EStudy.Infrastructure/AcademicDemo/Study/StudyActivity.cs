namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record StudyActivity(
    Guid Id,
    Guid LearnerId,
    string Title,
    string Module,
    string Status,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt,
    decimal? Percent,
    string? ActivityId = null,
    bool IsRetry = false,
    DateTimeOffset? StartedAt = null,
    Guid? CourseVersionId = null
);
