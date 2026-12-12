namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record CatalogActivity(
    string Id,
    string CompletionKey,
    string Module,
    string Title,
    string? Level,
    string Mode,
    int Version,
    StudyItem[] Items
);
