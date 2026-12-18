using EStudy.Application.Common;
using EStudy.Domain.Classroom;
using static EStudy.Application.Classroom.ClassroomAccess;

namespace EStudy.Application.Classroom;

public sealed class ClassroomDirectory(
    IPlatformSession session,
    IClassroomQueries queries,
    IClassroomStore classes,
    ILessonCommentStore comments
)
{
    // These public projections deliberately exclude pending/hidden classes and private account data.
    public Task<IReadOnlyList<ClassCard>> FindAsync(
        Guid? teacherId,
        long? topicId,
        byte level,
        string query,
        long after,
        int take,
        CancellationToken ct
    ) => queries.FindAsync(teacherId, topicId, level, query, after, take, ct);

    public Task<IReadOnlyList<ClassCard>> OpenClassesAsync(
        Guid? teacherId,
        CancellationToken ct
    ) => queries.OpenClassesAsync(teacherId, ct);

    public Task<IReadOnlyList<TeacherCard>> TeachersAsync(
        CancellationToken ct
    ) => queries.TeachersAsync(ct);

    public async Task<IReadOnlyList<ClassReview>> PendingAsync(
        Guid actor,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(actor, "class.approve", ct);
        var result = await queries.PendingAsync(ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<IReadOnlyList<ClassReview>> ReviewsAsync(
        Guid actor,
        long classId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireManagerAsync(actor, classId, ct);
        var result = await queries.ReviewsAsync(classId, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<IReadOnlyList<ClassEnrollment>> RosterAsync(
        Guid actor,
        long classId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireManagerAsync(actor, classId, ct);
        var result = await queries.ActiveEnrollmentsAsync(classId, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<ClassProgress> ProgressAsync(
        Guid learner,
        long classId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"learner:{learner:D}", ct);
        await session.RequireAsync(learner, "study.learn", ct);
        await session.LockAsync($"class:{classId}", ct);
        var classroom = await classes.FindAsync(classId, ct) ?? throw Missing();
        if (
            (await classes.EnrollmentAsync(classId, learner, ct))?.State
                != "Active"
            || classroom.EffectiveState(
                await classes.CurrentAsync(classId, ct),
                await classes.TeacherActiveAsync(classroom.TeacherId, ct)
            )
                is not ("Open" or "Closed")
        )
            throw Missing();
        var result = new ClassProgress(
            classId,
            await queries.ProgressAsync(learner, classId, ct)
        );
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<IReadOnlyList<CommentView>> CommentsAsync(
        Guid actor,
        long classId,
        long lessonId,
        bool moderate,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"class:{classId}", ct);
        await session.LockAsync($"lesson:{lessonId}", ct);
        var classroom = await classes.FindAsync(classId, ct) ?? throw Missing();
        var owner = classroom.TeacherId == actor;
        if (moderate)
            await session.RequireAsync(
                actor,
                owner ? "comment.moderate.own" : "comment.moderate.all",
                ct
            );
        else
        {
            await session.RequireAsync(actor, "comment.write", ct);
            if (!owner)
                await session.RequireAsync(actor, "study.learn", ct);
            if (
                !await comments.AvailableAsync(classId, lessonId, ct)
                || (
                    !owner
                    && (
                        await classes.EnrollmentAsync(classId, actor, ct)
                    )?.State != "Active"
                )
            )
                throw Missing();
        }
        var result = await queries.CommentsAsync(
            classId,
            lessonId,
            moderate,
            ct
        );
        await tx.CommitAsync(ct);
        return result;
    }

    private async Task RequireManagerAsync(
        Guid actor,
        long classId,
        CancellationToken ct
    )
    {
        await session.LockAsync($"class:{classId}", ct);
        var classroom = await classes.FindAsync(classId, ct) ?? throw Missing();
        await session.RequireAsync(
            actor,
            classroom.TeacherId == actor ? "class.manage.own" : "class.approve",
            ct
        );
    }
}
