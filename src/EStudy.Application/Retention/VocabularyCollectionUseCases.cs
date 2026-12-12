using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Retention;

public sealed record VocabularyCollectionSummaryDto(Guid Id, string Slug, string Title);
public sealed record VocabularyGroupDto(Guid Id, string Title, string Level, string TopicSlug, int Position);
public sealed record VocabularyCollectionDetailDto(VocabularyCollectionSummaryDto Collection, IReadOnlyList<VocabularyGroupDto> Groups);
public sealed record VocabularyCollectionDetail(Guid AccountId, VocabularyCollectionSummaryDto Collection,
    IReadOnlyList<VocabularyGroupDto> Groups);
public sealed record VocabularyCollectionFilter(ProficiencyLevel? Level, string? TopicSlug, string? Search);

// Only published collections. Apply both group facets to the same group,
// then page ordered collection summaries. Return groups by position, then ID.
// Entry pages require the exact collection/group pair and exclude retired
// or unapproved senses before paging by membership position, then entry ID.
public interface IVocabularyCollectionQueries
{
    Task<IReadOnlyList<VocabularyCollectionSummaryDto>> ListAsync(VocabularyCollectionFilter filter, int skip, int take, CancellationToken ct);
    Task<VocabularyCollectionDetailDto?> DetailAsync(string slug, CancellationToken ct);
    // Null means no visible matching group. A visible group can have zero entries.
    Task<IReadOnlyList<VocabularyEntryDto>?> EntriesAsync(string slug, Guid groupId, int skip, int take, CancellationToken ct);
}

public sealed class VocabularyCollectionUseCases(IVocabularyCollectionQueries queries, LearnerOnboarding onboarding)
{
    private const int PageSize = 50;
    private const int MaxPage = 10000;
    private const int MaxSlugLength = 80;
    private const int MaxSearchLength = 160;

    public async Task<VocabularyPage<VocabularyCollectionSummaryDto>> ListAsync(Actor actor, string? level, string? topic,
        string? q, int page, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var skip = Skip(page);
        var filter = new VocabularyCollectionFilter(ParseLevel(level), ParseTopic(topic), ParseSearch(q));
        var rows = await queries.ListAsync(filter, skip, PageSize + 1, ct);
        return ToPage(actor, rows);
    }

    public async Task<VocabularyCollectionDetail> DetailAsync(Actor actor, string slug, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (!TryNormalizeSlug(slug, out var normalized))
            throw CollectionNotFound();
        var detail = await queries.DetailAsync(normalized, ct) ?? throw CollectionNotFound();
        return new(actor.Id, detail.Collection, detail.Groups);
    }

    public async Task<VocabularyPage<VocabularyEntryDto>> GroupAsync(Actor actor, string slug, Guid groupId, int page,
        CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var skip = Skip(page);
        if (groupId == Guid.Empty || !TryNormalizeSlug(slug, out var normalized))
            throw GroupNotFound();
        var rows = await queries.EntriesAsync(normalized, groupId, skip, PageSize + 1, ct) ?? throw GroupNotFound();
        return ToPage(actor, rows);
    }

    private static ProficiencyLevel? ParseLevel(string? level)
    {
        if (string.IsNullOrWhiteSpace(level))
            return null;
        var value = level.Trim();
        if (Enum.TryParse<ProficiencyLevel>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) &&
            string.Equals(parsed.ToString(), value, StringComparison.OrdinalIgnoreCase))
            return parsed;
        throw new UseCaseException(400, "retention.invalid_level", "Choose a level between A1 and C2.");
    }

    private static string? ParseTopic(string? topic)
    {
        if (string.IsNullOrWhiteSpace(topic))
            return null;
        if (Topic.TryFromSlug(topic, out var resolved))
            return resolved.Slug;
        throw new UseCaseException(400, "retention.invalid_topic", "Choose a topic from the predefined list.");
    }

    private static string? ParseSearch(string? search)
    {
        var trimmed = search?.Trim();
        if (trimmed is { Length: > MaxSearchLength } || search?.Any(char.IsControl) == true)
            throw new UseCaseException(400, "retention.invalid_search", "Search must contain at most 160 characters and no control characters.");
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static bool TryNormalizeSlug(string? slug, out string normalized)
    {
        normalized = string.Empty;
        if (slug is null || slug.Length is < 1 or > MaxSlugLength || slug[0] == '-' || slug[^1] == '-' ||
            slug.Contains("--", StringComparison.Ordinal) || slug.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            return false;
        normalized = slug.ToLowerInvariant();
        return true;
    }

    private static int Skip(int page) => page is >= 1 and <= MaxPage ? (page - 1) * PageSize :
        throw new UseCaseException(400, "retention.invalid_page", "Page must be between 1 and 10000.");

    private static VocabularyPage<T> ToPage<T>(Actor actor, IReadOnlyList<T> rows) =>
        new(actor.Id, rows.Take(PageSize).ToArray(), rows.Count > PageSize);

    private static UseCaseException CollectionNotFound() => new(404, "retention.collection_not_found", "Vocabulary collection not found.");

    private static UseCaseException GroupNotFound() => new(404, "retention.group_not_found", "Vocabulary group not found.");
}
