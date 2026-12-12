namespace EStudy.Application.Discussions;

public sealed record DiscussionCommentDto(
    Guid Id,
    string? Name,
    string AuthorKind,
    string Text,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    DateTimeOffset? RemovedAt,
    Guid Revision,
    bool Own
);
