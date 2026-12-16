namespace EStudy.Application.Discussions;

public sealed record DiscussionThreadPageDto(
    int Page,
    bool HasMore,
    bool CanModerate,
    IReadOnlyList<DiscussionThreadDto> Items
);
