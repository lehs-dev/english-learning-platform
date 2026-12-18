using EStudy.Application.Common;
using EStudy.Domain.Classroom;
using static EStudy.Application.Classroom.ClassroomAccess;

namespace EStudy.Application.Classroom;

public sealed class LessonCommentService(
    IClassroomStore classes,
    ILessonCommentStore comments,
    IPlatformSession session,
    TimeProvider clock
)
{
    public async Task<LessonComment> WriteAsync(
        Guid actor,
        long classId,
        long lessonId,
        string text,
        long? parentId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"class:{classId}", ct);
        await session.LockAsync($"lesson:{lessonId}", ct);
        await session.RequireAsync(actor, "comment.write", ct);
        var classroom = await classes.FindAsync(classId, ct) ?? throw Missing();
        if (classroom.TeacherId != actor)
            await session.RequireAsync(actor, "study.learn", ct);
        if (
            !await comments.AvailableAsync(classId, lessonId, ct)
            || (
                classroom.TeacherId != actor
                && (await classes.EnrollmentAsync(classId, actor, ct))?.State
                    != "Active"
            )
        )
            throw Missing();
        var parent = parentId is long id
            ? await comments.FindAsync(lessonId, id, ct) ?? throw Missing()
            : null;
        var comment = LessonComment.Write(
            classId,
            lessonId,
            actor,
            text,
            clock.GetUtcNow().UtcDateTime,
            parent
        );
        comments.Add(comment);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return comment;
    }

    public async Task ReviseAsync(
        Guid actor,
        long classId,
        long lessonId,
        long id,
        string? body,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"class:{classId}", ct);
        await session.LockAsync($"lesson:{lessonId}", ct);
        await session.RequireAsync(actor, "comment.write", ct);
        var item = await comments.FindAsync(lessonId, id, ct)
            ?? throw Missing();
        if (
            item.AuthorId != actor
            || item.ClassId != classId
            || !await comments.AvailableAsync(classId, lessonId, ct)
        )
            throw Missing();
        if (
            (await classes.FindAsync(classId, ct))?.TeacherId != actor
            && (await classes.EnrollmentAsync(classId, actor, ct))?.State
                != "Active"
        )
            throw Missing();
        RequireCurrent(item.Stamp, stamp);
        item.Revise(actor, body, clock.GetUtcNow().UtcDateTime);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task HideAsync(
        Guid actor,
        long classId,
        long lessonId,
        long commentId,
        byte[] stamp,
        string reason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"class:{classId}", ct);
        await session.LockAsync($"lesson:{lessonId}", ct);
        var classroom = await classes.FindAsync(classId, ct) ?? throw Missing();
        await session.RequireAsync(
            actor,
            classroom.TeacherId == actor
                ? "comment.moderate.own"
                : "comment.moderate.all",
            ct
        );
        var comment = await comments.FindAsync(lessonId, commentId, ct)
            ?? throw Missing();
        if (comment.ClassId != classId)
            throw Missing();
        RequireCurrent(comment.Stamp, stamp);
        var utc = clock.GetUtcNow().UtcDateTime;
        comment.Hide(actor, utc);
        session.Audit(
            actor,
            "comment.hide",
            "Comment",
            commentId.ToString(),
            Reason(reason),
            utc
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
    }
}
