namespace EStudy.Application.Content;

public sealed record CatalogItem(
    Guid Id,
    string Title,
    string Level,
    DateTimeOffset? PublishedAt,
    int PriceVnd = 0,
    string? TeacherName = null,
    Guid? CourseId = null
);
