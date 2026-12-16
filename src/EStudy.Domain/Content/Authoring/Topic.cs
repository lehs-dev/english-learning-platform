using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

// Predefined discovery topics for UC-18 (owner-approved list, 2026-12-03).
// Topics are lookup data, not free text: a course may only pick from this
// catalogue. Slugs are stable identifiers; renaming a topic means adding a
// new slug, never reusing an old slug for a different meaning (PR #3).
public sealed class Topic
{
    private Topic() { }

    private Topic(Guid id, string slug, string name)
    {
        Id = id;
        Slug = slug;
        Name = name;
    }

    public Guid Id { get; private set; }
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    public const int MaxPerCourse = 3;

    private static readonly (
        Guid Id,
        string Slug,
        string Name
    )[] CatalogueEntries =
    [
        (
            Guid.Parse("574b9de6-8705-45dc-960b-5a1dc37002e2"),
            "grammar",
            "Grammar"
        ),
        (
            Guid.Parse("d175a7d4-748d-4498-bdbe-32062fbd1cd1"),
            "vocabulary",
            "Vocabulary"
        ),
        (
            Guid.Parse("318281e2-b1f3-464d-ba12-be2528166eeb"),
            "speaking",
            "Speaking"
        ),
        (
            Guid.Parse("54c48f70-02ba-49c2-b91d-5c09c2fbcecb"),
            "listening",
            "Listening"
        ),
        (
            Guid.Parse("24b888f2-9264-4885-87f5-d62b65d8d211"),
            "reading",
            "Reading"
        ),
        (
            Guid.Parse("fa8a39c3-8913-49f2-bf79-40e33befb347"),
            "writing",
            "Writing"
        ),
        (
            Guid.Parse("aec8acef-eafd-4dc4-a43a-b2f9057db846"),
            "pronunciation",
            "Pronunciation"
        ),
        (
            Guid.Parse("48bbe108-0f19-400d-81e6-db22a313c637"),
            "travel",
            "Travel"
        ),
    ];

    public static IReadOnlyList<Topic> Catalogue { get; } =
        CatalogueEntries.Select(e => new Topic(e.Id, e.Slug, e.Name)).ToArray();

    public static bool TryFromSlug(string? slug, out Topic topic)
    {
        topic = null!;
        if (string.IsNullOrWhiteSpace(slug))
            return false;
        var normalized = slug.Trim().ToLowerInvariant();
        var entry = CatalogueEntries.FirstOrDefault(e => e.Slug == normalized);
        if (entry == default)
            return false;
        topic = new Topic(entry.Id, entry.Slug, entry.Name);
        return true;
    }

    public static Topic FromSlug(string slug)
    {
        if (!TryFromSlug(slug, out var topic))
            throw new DomainException(
                "content.invalid_topic",
                $"Unknown topic: {slug?.Trim()}."
            );
        return topic;
    }

    internal static bool IsCatalogueTopic(Topic topic) =>
        CatalogueEntries.Any(e => e.Id == topic.Id && e.Slug == topic.Slug);

    internal static List<Topic> ValidateSelection(IReadOnlyList<Topic>? topics)
    {
        if (topics is null || topics.Count == 0)
            return [];
        if (topics.Count > Topic.MaxPerCourse)
            throw new DomainException(
                "content.invalid_topic",
                $"Choose at most {Topic.MaxPerCourse} topics."
            );
        if (
            topics.Any(t => t is null)
            || topics.Select(t => t.Id).Distinct().Count() != topics.Count
        )
            throw new DomainException(
                "content.invalid_topic",
                "Topics must be distinct."
            );
        if (topics.Any(t => !Topic.IsCatalogueTopic(t)))
            throw new DomainException(
                "content.invalid_topic",
                "Topics must come from the predefined list."
            );
        return topics.ToList();
    }
}
