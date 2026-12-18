using EStudy.Domain.Common;

namespace EStudy.Domain.Classroom;

public sealed class LessonComment
{
    private LessonComment() { }

    public long Id { get; private set; }
    public long ClassId { get; private set; }
    public long LessonId { get; private set; }
    public long? ParentId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = null!;
    public string State { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? EditedAt { get; private set; }
    public Guid? ModeratedBy { get; private set; }
    public DateTime? ModeratedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static LessonComment Write(
        long classId,
        long lessonId,
        Guid author,
        string body,
        DateTime utc,
        LessonComment? parent = null
    )
    {
        if (
            classId <= 0
            || lessonId <= 0
            || author == Guid.Empty
            || utc.Kind != DateTimeKind.Utc
            || string.IsNullOrWhiteSpace(body)
            || body.Trim().Length > 2000
        )
            throw new DomainException(
                "class.invalid_comment",
                "Provide a lesson, author, and non-empty comment of up to 2000 characters."
            );
        if (
            parent is not null
            && (
                parent.ClassId != classId
                || parent.LessonId != lessonId
                || parent.State != "Visible"
            )
        )
            throw new DomainException(
                "class.invalid_reply",
                "Reply to a visible comment on the same lesson."
            );
        return new LessonComment
        {
            ClassId = classId,
            LessonId = lessonId,
            AuthorId = author,
            Body = body.Trim(),
            State = "Visible",
            CreatedAt = utc,
            ParentId = parent?.Id,
        };
    }

    public void Revise(Guid actor, string? body, DateTime utc)
    {
        if (
            AuthorId != actor
            || State != "Visible"
            || utc < CreatedAt
            || body != null
                && (string.IsNullOrWhiteSpace(body) || body.Length > 2000)
        )
            throw new DomainException(
                "comment.invalid_edit",
                "Comment unavailable."
            );
        if (body == null)
            State = "Removed";
        else
            Body = body.Trim();
        EditedAt = utc;
    }

    public void Hide(Guid moderator, DateTime utc)
    {
        if (
            State != "Visible"
            || moderator == Guid.Empty
            || utc.Kind != DateTimeKind.Utc
            || utc < CreatedAt
        )
            throw new DomainException(
                "class.comment_moderation_conflict",
                "Only a visible comment can be hidden."
            );
        State = "Hidden";
        ModeratedBy = moderator;
        ModeratedAt = utc;
    }
}
