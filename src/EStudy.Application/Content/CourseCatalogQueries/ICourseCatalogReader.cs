namespace EStudy.Application.Content;

public interface ICourseCatalogReader
{
    Task<CatalogPage> CatalogAsync(CatalogFilter filter, CancellationToken ct);
    Task<CoursePreview?> PreviewAsync(
        Guid id,
        string? topicSlug,
        CancellationToken ct
    );
}
