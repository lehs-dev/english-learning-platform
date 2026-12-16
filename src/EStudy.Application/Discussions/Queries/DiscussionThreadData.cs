namespace EStudy.Application.Discussions;

public sealed record DiscussionThreadData(
    IReadOnlyList<DiscussionCommentSnapshot> Roots,
    IReadOnlyList<DiscussionCommentSnapshot> Replies,
    IReadOnlyDictionary<Guid, string?> AuthorNames
);
