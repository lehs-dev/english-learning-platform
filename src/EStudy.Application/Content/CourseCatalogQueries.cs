using EStudy.Application.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed class CourseCatalogQueries(ICourseCatalogReader queries)
{
    public async Task<CatalogPage> CatalogAsync(
        string? level,
        string? search,
        int page,
        CancellationToken ct,
        string? topic = null,
        Guid? teacher = null,
        bool? paid = null,
        string? skill = null,
        Guid? excludeEnrolledBy = null
    )
    {
        ProficiencyLevel? parsedLevel = null;
        if (!string.IsNullOrWhiteSpace(level))
        {
            if (!CourseInput.TryParseLevel(level, out var parsed))
                throw new UseCaseException(
                    400,
                    "content.invalid_level",
                    "Choose A1–C2."
                );
            parsedLevel = parsed;
        }
        var query = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (query is { Length: > 160 })
            throw new UseCaseException(
                400,
                "content.invalid_search",
                "Search must contain 1 to 160 characters."
            );
        return await queries.CatalogAsync(
            new CatalogFilter(
                parsedLevel,
                query,
                Math.Clamp(page, 1, 1000),
                NormalizeTopicSlug(topic),
                teacher,
                paid,
                NormalizeTopicSlug(skill),
                excludeEnrolledBy
            ),
            ct
        );
    }

    private static string? NormalizeTopicSlug(string? topic)
    {
        if (string.IsNullOrWhiteSpace(topic))
            return null;
        if (Topic.TryFromSlug(topic, out var resolved))
            return resolved.Slug;
        throw new UseCaseException(
            400,
            "content.invalid_topic",
            "Choose a topic from the predefined list."
        );
    }

    // Return the same response for unpublished and missing versions.
    public async Task<CoursePreview> PreviewAsync(
        Guid id,
        CancellationToken ct,
        string? topic = null
    )
    {
        if (id == Guid.Empty)
            throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
        return await queries.PreviewAsync(id, NormalizeTopicSlug(topic), ct)
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
    }
}
