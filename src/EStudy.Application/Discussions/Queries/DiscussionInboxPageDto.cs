namespace EStudy.Application.Discussions;

public sealed record DiscussionInboxPageDto(
    int Page,
    bool HasMore,
    IReadOnlyList<DiscussionInboxItemDto> Items
);
