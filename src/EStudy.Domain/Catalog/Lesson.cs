using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class Lesson
{
    private Lesson() { }

    public long Id { get; private set; }
    public string Module { get; private set; } = null!;
    public long? ClassId { get; private set; }
    public Guid? SectionKey { get; private set; }
    public int? SortNo { get; private set; }
    public Guid CreatedBy { get; private set; }
    public string Visibility { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static Lesson Create(
        Guid actor,
        string module,
        long? classId,
        int? sortNo,
        Guid? sectionKey,
        DateTime utc
    )
    {
        CatalogRules.RequireAuthor(actor, utc);
        if (module == "Class")
        {
            if (
                classId is null or <= 0
                || sortNo is null or <= 0
                || sectionKey == Guid.Empty
            )
                throw new DomainException(
                    "catalog.invalid_scope",
                    "Class lessons require a class and position."
                );
        }
        else if (
            module
                is not (
                    "Typing"
                    or "Vocab"
                    or "Grammar"
                    or "Pronounce"
                    or "Sentence"
                    or "Passage"
                    or "News"
                    or "Video"
                )
            || classId != null
            || sectionKey != null
            || sortNo != null
        )
            throw new DomainException(
                "catalog.invalid_scope",
                "Self-study lessons cannot have class placement."
            );
        return new Lesson
        {
            CreatedBy = actor,
            Module = module,
            ClassId = classId,
            SortNo = sortNo,
            SectionKey = sectionKey,
            CreatedAt = utc,
            Visibility = "Active",
        };
    }

    public LessonVersion CreateDraft(
        int versionNo,
        Guid actor,
        string title,
        byte cefr,
        short minutes,
        string completionRule,
        DateTime utc,
        string? sourceName = null,
        string? sourceUrl = null,
        DateTime? sourcePublishedAt = null
    )
    {
        if (Visibility == "Archived" || versionNo <= 0 || utc < CreatedAt)
            throw new DomainException(
                "catalog.invalid_draft",
                "Cannot create this lesson version."
            );
        return LessonVersion.Draft(
            this,
            versionNo,
            actor,
            title,
            cefr,
            minutes,
            completionRule,
            utc,
            sourceName,
            sourceUrl,
            sourcePublishedAt
        );
    }

    public void Move(int sortNo, Guid? sectionKey)
    {
        if (
            Module != "Class"
            || sortNo <= 0
            || sectionKey == Guid.Empty
            || Visibility == "Archived"
        )
            throw new DomainException(
                "catalog.invalid_placement",
                "Only class lessons can have a valid class position."
            );
        SortNo = sortNo;
        SectionKey = sectionKey;
    }

    public void SetVisibility(string visibility)
    {
        if (
            Visibility == "Archived"
            || visibility is not ("Active" or "Hidden" or "Archived")
        )
            throw new DomainException(
                "catalog.invalid_visibility",
                "Cannot change lesson visibility."
            );
        Visibility = visibility;
    }
}
