namespace EStudy.Application.Identity;

public sealed record TeacherApplicationQueuePage(
    Guid AccountId,
    int Page,
    bool HasMore,
    IReadOnlyList<TeacherApplicationQueueItem> Items
);
