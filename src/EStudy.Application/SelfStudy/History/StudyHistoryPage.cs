namespace EStudy.Application.SelfStudy;

public sealed record StudyHistoryPage(
    IEnumerable<IStudyHistoryEntry> Items,
    int Page,
    int PageSize,
    bool HasMore
);
