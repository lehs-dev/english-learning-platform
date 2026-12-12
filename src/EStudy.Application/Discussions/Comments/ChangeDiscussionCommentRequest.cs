namespace EStudy.Application.Discussions;

public sealed record ChangeDiscussionCommentRequest(
    Guid Revision,
    string? Text,
    bool Remove
);
