namespace EStudy.Application.Discussions;

public sealed record CreateDiscussionCommentRequest(
    Guid RequestId,
    Guid? ParentId,
    string? Text
);
