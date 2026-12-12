namespace EStudy.Application.Discussions;

public sealed record ModerateDiscussionCommentRequest(
    Guid Revision,
    string? Reason
);
