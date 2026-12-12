namespace EStudy.Application.Discussions;

public sealed record DiscussionThreadDto(
    DiscussionCommentDto Comment,
    IReadOnlyList<DiscussionCommentDto> Replies
);
