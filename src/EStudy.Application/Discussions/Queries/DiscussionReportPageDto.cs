namespace EStudy.Application.Discussions;

public sealed record DiscussionReportPageDto(
    int Page,
    bool HasMore,
    IReadOnlyList<DiscussionReportItemDto> Items,
    bool CanAssign
);
