using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class LessonVersion
{
    private LessonVersion() { }

    public long Id { get; private set; }
    public long LessonId { get; private set; }
    public int VersionNo { get; private set; }
    public string Title { get; private set; } = null!;
    public byte Cefr { get; private set; }
    public short Minutes { get; private set; }
    public string CompletionRule { get; private set; } = null!;

    // Legacy Manual remains reserved for classroom lessons. SelfPaced has the
    // same confirmation gesture, but may satisfy a learner's plan and earn XP.
    public static bool Supports(string module, string rule) =>
        rule switch
        {
            "Manual" => module == "Class",
            "SelfPaced" => module
                is "Video"
                    or "Grammar"
                    or "Passage"
                    or "News"
                    or "Pronounce",
            "CardsOrQuiz" => module == "Vocab",
            "AllRequired" => module != "Class",
            _ => false,
        };

    public string State { get; private set; } = null!;
    public string? SourceName { get; private set; }
    public string? SourceUrl { get; private set; }
    public DateTime? SourcePublishedAt { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid? PublishedBy { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    internal static LessonVersion Draft(
        Lesson lesson,
        int versionNo,
        Guid actor,
        string title,
        byte cefr,
        short minutes,
        string completionRule,
        DateTime utc,
        string? sourceName,
        string? sourceUrl,
        DateTime? sourcePublishedAt
    )
    {
        CatalogRules.RequireAuthor(actor, utc);
        var version = new LessonVersion
        {
            LessonId = lesson.Id,
            VersionNo = versionNo,
            CreatedBy = actor,
            CreatedAt = utc,
            State = "Draft",
        };
        version.Edit(
            lesson,
            title,
            cefr,
            minutes,
            completionRule,
            sourceName,
            sourceUrl,
            sourcePublishedAt
        );
        return version;
    }

    public void Edit(
        Lesson lesson,
        string title,
        byte cefr,
        short minutes,
        string completionRule,
        string? sourceName = null,
        string? sourceUrl = null,
        DateTime? sourcePublishedAt = null
    )
    {
        RequireDraft();
        if (
            lesson.Id != LessonId
            || cefr is < 1 or > 6
            || minutes <= 0
            || !Supports(lesson.Module, completionRule)
        )
            throw new DomainException(
                "catalog.invalid_version",
                "Verify lesson, level, minutes and completion rule."
            );
        var link = CatalogRules.Optional(sourceUrl, 900, "Source URL");
        if (
            (
                link != null
                && (
                    !Uri.TryCreate(link, UriKind.Absolute, out var uri)
                    || uri.Scheme is not ("http" or "https")
                )
            ) || sourcePublishedAt is { Kind: not DateTimeKind.Utc }
        )
            throw new DomainException(
                "catalog.invalid_source",
                "Use a web URL and a UTC publication time."
            );
        var name = CatalogRules.Optional(sourceName, 180, "Source name");
        Title = CatalogRules.Required(title, 240, "Title");
        Cefr = cefr;
        Minutes = minutes;
        CompletionRule = completionRule;
        SourceName = name;
        SourceUrl = link;
        SourcePublishedAt = sourcePublishedAt;
    }

    public LessonBlock AddBlock(
        int sortNo,
        string kind,
        string? textEn = null,
        string? textVi = null,
        long? assetId = null,
        bool required = true,
        long? senseId = null,
        long? soundId = null,
        string? unit = null,
        int? startMs = null,
        int? endMs = null,
        string? hint = null,
        string? explanation = null,
        IReadOnlyList<string>? acceptedAnswers = null
    )
    {
        RequireDraft();
        return LessonBlock.Create(
            Id,
            sortNo,
            kind,
            textEn,
            textVi,
            assetId,
            required,
            senseId,
            soundId,
            unit,
            startMs,
            endMs,
            hint,
            explanation,
            acceptedAnswers
        );
    }

    public VersionTopic AddTopic(long topicId)
    {
        RequireDraft();
        return VersionTopic.Create(Id, topicId);
    }

    public void ValidatePublication(IReadOnlyList<LessonPart> parts)
    {
        RequireDraft();
        if (
            parts.Count == 0
            || (
                CompletionRule == "AllRequired"
                && !parts.Any(x => x.Block.Required)
            )
            || (
                CompletionRule == "CardsOrQuiz"
                && !parts.Any(x => x.Block.Kind is "Card" or "Quiz")
            )
            || (
                CompletionRule == "SelfPaced"
                && parts.Any(x =>
                    x.Block.Required
                    && x.Block.Kind is "Typing" or "Translation" or "Quiz"
                )
            )
            || parts.Select(x => x.Block.SortNo).Distinct().Count()
                != parts.Count
        )
            throw new DomainException(
                "catalog.invalid_structure",
                "Provide content at distinct positions and at least one required block for self-study."
            );
        foreach (var part in parts)
        {
            var block = part.Block;
            if (
                block.VersionId != Id
                || (
                    CompletionRule == "Manual"
                    && block.Kind
                        is not (
                            "Video"
                            or "Audio"
                            or "Text"
                            or "Document"
                            or "Quiz"
                        )
                )
            )
                throw new DomainException(
                    "catalog.invalid_structure",
                    "A block is not permitted in this lesson version."
                );
            block.ValidateChoices(part.Choices);
        }
    }

    public void Publish(
        Guid publisher,
        DateTime utc,
        IReadOnlyList<LessonPart> parts
    )
    {
        CatalogRules.RequireAuthor(publisher, utc);
        ValidatePublication(parts);
        if (utc < CreatedAt)
            throw new DomainException(
                "catalog.invalid_publish_time",
                "Publication must follow creation."
            );
        PublishedBy = publisher;
        PublishedAt = utc;
        State = "Live";
    }

    public void Retire()
    {
        if (State != "Live")
            throw new DomainException(
                "catalog.not_live",
                "Only a live lesson version can be retired."
            );
        State = "Retired";
    }

    public void Block()
    {
        if (State is not ("Live" or "Retired"))
            throw new DomainException(
                "catalog.not_published",
                "Only a published lesson version can be blocked."
            );
        State = "Blocked";
    }

    private void RequireDraft()
    {
        if (State != "Draft" || PublishedAt.HasValue)
            throw new DomainException(
                "catalog.version_frozen",
                "Create a new draft to change published content."
            );
    }
}
