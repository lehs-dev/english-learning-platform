namespace EStudy.Application.Content;

public sealed record PublishedVersionItem(
    Guid Id,
    string Title,
    int Number,
    Guid Revision,
    bool IsBlocked,
    Guid? BlockId = null,
    bool IsActive = false,
    bool IsArchived = false
);
