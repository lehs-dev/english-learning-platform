namespace EStudy.Application.Governance;

public sealed record ModerationItem(
    Guid Id,
    string Kind,
    Guid CourseId,
    string Stage,
    bool AssignedToMe,
    Guid Revision,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt
);
