using EStudy.Domain.Common;

namespace EStudy.Domain.Classroom;

public sealed class TeachingClass
{
    private TeachingClass() { }

    public long Id { get; private set; }
    public Guid TeacherId { get; private set; }
    public long TopicId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public byte MinLevel { get; private set; }
    public byte MaxLevel { get; private set; }
    public string Gate { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static TeachingClass Create(
        Guid teacherId,
        long topicId,
        string title,
        string description,
        byte minLevel,
        byte maxLevel,
        DateTime utc
    )
    {
        if (teacherId == Guid.Empty || utc.Kind != DateTimeKind.Utc)
            throw new DomainException(
                "class.invalid_owner",
                "A teacher and UTC creation time are required."
            );
        var value = new TeachingClass
        {
            TeacherId = teacherId,
            Gate = "Closed",
            CreatedAt = utc,
        };
        value.Edit(
            teacherId,
            topicId,
            title,
            description,
            minLevel,
            maxLevel,
            null
        );
        return value;
    }

    public void Edit(
        Guid owner,
        long topicId,
        string title,
        string description,
        byte minLevel,
        byte maxLevel,
        ClassReview? current
    )
    {
        RequireOwner(owner);
        if (current?.Outcome == "Pending" || Gate is "Hidden" or "Archived")
            throw new DomainException(
                "class.not_editable",
                "The class cannot be edited now."
            );
        if (
            topicId <= 0
            || string.IsNullOrWhiteSpace(title)
            || title.Trim().Length > 180
            || string.IsNullOrWhiteSpace(description)
            || description.Trim().Length > 1200
            || minLevel is < 1 or > 6
            || maxLevel < minLevel
            || maxLevel > 6
        )
            throw new DomainException(
                "class.invalid_details",
                "Provide a topic, title, description and ordered CEFR range."
            );
        TopicId = topicId;
        Title = title.Trim();
        Description = description.Trim();
        MinLevel = minLevel;
        MaxLevel = maxLevel;
    }

    public void RequireOwner(Guid actor)
    {
        if (actor != TeacherId)
            throw new DomainException(
                "class.not_owner",
                "Only the owner can manage this class."
            );
    }

    public string EffectiveState(ClassReview? current, bool teacherActive)
    {
        if (
            current is not null
            && (
                current.ClassId != Id
                || current.TeacherId != TeacherId
                || !current.IsCurrent
            )
        )
            throw new DomainException(
                "class.review_mismatch",
                "The current review must belong to this class."
            );
        if (Gate == "Archived")
            return "Archived";
        if (!teacherActive || Gate == "Hidden")
            return "Hidden";
        return current?.Outcome switch
        {
            "Approved" => Gate,
            "Pending" => "Pending",
            "Returned" => "Returned",
            _ => "Draft",
        };
    }

    public ClassReview SubmitForReview(
        Guid owner,
        ClassReview? current,
        DateTime utc
    )
    {
        RequireOwner(owner);
        if (
            EffectiveState(current, true) is not ("Draft" or "Returned")
            || utc.Kind != DateTimeKind.Utc
            || utc < CreatedAt
            || utc < current?.DecidedAt
        )
            throw new DomainException(
                "class.submission_conflict",
                "Only a draft or returned class can be submitted."
            );
        var next = ClassReview.Pending(
            Id,
            TeacherId,
            checked((current?.RoundNo ?? 0) + 1),
            utc
        );
        current?.Supersede();
        return next;
    }

    public void Decide(
        ClassReview current,
        Guid reviewer,
        bool approve,
        string? reason,
        DateTime utc
    )
    {
        if (EffectiveState(current, true) != "Pending")
            throw new DomainException(
                "class.review_closed",
                "A pending review is required."
            );
        current.Decide(reviewer, approve, reason, utc);
    }

    public void SetGate(Guid actor, ClassReview? current, string gate)
    {
        RequireOwner(actor);
        if (
            EffectiveState(current, true) is not ("Closed" or "Open")
            || gate is not ("Open" or "Closed" or "Archived")
        )
            throw new DomainException(
                "class.gate_conflict",
                "Change enrollment only on an approved, visible class."
            );
        Gate = gate;
    }

    public void SetHidden(bool hidden)
    {
        if (Gate == "Archived" || (!hidden && Gate != "Hidden"))
            throw new DomainException(
                "class.visibility_conflict",
                "This class cannot change visibility."
            );
        Gate = hidden ? "Hidden" : "Closed";
    }

    public ClassSection AddSection(Guid owner, string title, int sortNo)
    {
        RequireOwner(owner);
        if (Gate is "Hidden" or "Archived")
            throw new DomainException(
                "class.not_editable",
                "This class is not editable."
            );
        return ClassSection.Create(Id, title, sortNo);
    }

    public ClassEnrollment Join(
        Guid learner,
        ClassReview? current,
        ClassEnrollment? existing,
        DateTime utc
    )
    {
        if (
            learner == Guid.Empty
            || learner == TeacherId
            || EffectiveState(current, true) != "Open"
        )
            throw new DomainException(
                "class.enrollment_closed",
                "Enrollment requires an open class and a distinct learner."
            );
        if (
            existing is not null
            && (existing.ClassId != Id || existing.LearnerId != learner)
        )
            throw new DomainException(
                "class.enrollment_mismatch",
                "Enrollment does not belong to this class and learner."
            );
        var membership = existing ?? ClassEnrollment.New(Id, learner);
        membership.Join(utc);
        return membership;
    }
}
