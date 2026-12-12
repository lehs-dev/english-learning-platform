namespace EStudy.Application.Content;

public sealed record TakedownResult(
    Guid CourseVersionId,
    DateTimeOffset BlockedAt
);
