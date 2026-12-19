using EStudy.Application.Common;
using EStudy.Domain.Classroom;
using static EStudy.Application.Classroom.ClassroomAccess;

namespace EStudy.Application.Classroom;

public sealed class ClassroomService(
    IClassroomStore store,
    IPlatformSession session,
    TimeProvider clock
)
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task<TeachingClass> CreateAsync(
        Guid actor,
        long topicId,
        string title,
        string description,
        byte minLevel,
        byte maxLevel,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(actor, "class.create", ct);
        var value = TeachingClass.Create(
            actor,
            topicId,
            title,
            description,
            minLevel,
            maxLevel,
            UtcNow
        );
        store.Add(value);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return value;
    }

    public async Task<TeachingClass> EditAsync(
        Guid actor,
        long classId,
        byte[] stamp,
        long topicId,
        string title,
        string description,
        byte minLevel,
        byte maxLevel,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var value = await LoadAsync(actor, classId, "class.manage.own", ct);
        RequireCurrent(value.Stamp, stamp);
        value.Edit(
            actor,
            topicId,
            title,
            description,
            minLevel,
            maxLevel,
            await store.CurrentAsync(classId, ct)
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return value;
    }

    internal async Task RequireMaterialAsync(
        long classId,
        bool publishedOnly,
        CancellationToken ct
    )
    {
        if (
            (await store.MaterialAsync(classId, publishedOnly, ct)).Lessons == 0
        )
            throw new UseCaseException(
                409,
                "resource.invalid_state",
                publishedOnly
                    ? "Publish a lesson before enrollment."
                    : "Prepare a valid lesson before review."
            );
    }

    public async Task<ClassReview> SubmitAsync(
        Guid actor,
        long classId,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var value = await LoadAsync(actor, classId, "class.submit.own", ct);
        RequireCurrent(value.Stamp, stamp);
        value.RequireOwner(actor);
        await RequireMaterialAsync(classId, false, ct);
        var previous = await store.CurrentAsync(classId, ct);
        var next = value.SubmitForReview(actor, previous, UtcNow);
        // Clear the filtered unique key before inserting the next round.
        if (previous != null)
            await session.SaveAsync(ct);
        store.Add(next);
        session.Audit(
            actor,
            "class.submit",
            "Class",
            classId.ToString(),
            null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return next;
    }

    public async Task<ClassReview> DecideAsync(
        Guid actor,
        long classId,
        long reviewId,
        byte[] stamp,
        bool approve,
        string? reason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var value = await LoadAsync(actor, classId, "class.approve", ct);
        var review = await store.CurrentAsync(classId, ct) ?? throw Missing();
        if (
            review.Id != reviewId
            || !await store.TeacherActiveAsync(value.TeacherId, ct)
        )
            throw Missing();
        RequireCurrent(review.Stamp, stamp);
        if (approve)
            await RequireMaterialAsync(classId, false, ct);
        value.Decide(review, actor, approve, reason, UtcNow);
        session.Audit(
            actor,
            approve ? "class.approve" : "class.return",
            "ClassReview",
            reviewId.ToString(),
            review.Reason is { Length: <= 600 } ? review.Reason : null,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return review;
    }

    public async Task<TeachingClass> SetGateAsync(
        Guid actor,
        long classId,
        byte[] stamp,
        string gate,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var value = await LoadAsync(actor, classId, "class.manage.own", ct);
        RequireCurrent(value.Stamp, stamp);
        value.RequireOwner(actor);
        if (gate == "Open")
            await RequireMaterialAsync(classId, true, ct);
        value.SetGate(actor, await store.CurrentAsync(classId, ct), gate);
        session.Audit(
            actor,
            "class.gate",
            "Class",
            classId.ToString(),
            gate,
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return value;
    }

    public async Task<TeachingClass> SetHiddenAsync(
        Guid actor,
        long classId,
        byte[] stamp,
        bool hidden,
        string reason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var value = await LoadAsync(actor, classId, "class.hide", ct);
        RequireCurrent(value.Stamp, stamp);
        value.SetHidden(hidden);
        session.Audit(
            actor,
            hidden ? "class.hide" : "class.restore",
            "Class",
            classId.ToString(),
            Reason(reason),
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return value;
    }

    public async Task<ClassSection> AddSectionAsync(
        Guid actor,
        long classId,
        string title,
        int position,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var value = await LoadAsync(actor, classId, "class.manage.own", ct);
        var section = value.AddSection(actor, title, position);
        store.Add(section);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return section;
    }

    public async Task<ClassEnrollment> JoinAsync(
        Guid actor,
        long classId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var value = await LoadAsync(actor, classId, "class.join", ct);
        if (!await store.TeacherActiveAsync(value.TeacherId, ct))
            throw Missing();
        var current = await store.CurrentAsync(classId, ct);
        var existing = await store.EnrollmentAsync(classId, actor, ct);
        await RequireMaterialAsync(classId, true, ct);
        var enrollment = value.Join(actor, current, existing, UtcNow);
        if (existing == null)
            store.Add(enrollment);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return enrollment;
    }

    public async Task<ClassEnrollment> LeaveAsync(
        Guid actor,
        long classId,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await LoadAsync(actor, classId, "class.join", ct);
        var enrollment = await store.EnrollmentAsync(classId, actor, ct)
            ?? throw Missing();
        RequireCurrent(enrollment.Stamp, stamp);
        enrollment.Leave(UtcNow);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return enrollment;
    }

    public async Task<ClassEnrollment> ModerateAsync(
        Guid actor,
        long classId,
        Guid learner,
        byte[] stamp,
        bool allowRejoin,
        string reason,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var value = await LoadAsync(actor, classId, "class.manage.own", ct);
        value.RequireOwner(actor);
        var enrollment = await store.EnrollmentAsync(classId, learner, ct)
            ?? throw Missing();
        RequireCurrent(enrollment.Stamp, stamp);
        if (allowRejoin)
            enrollment.AllowRejoin();
        else
            enrollment.Remove(UtcNow);
        session.Audit(
            actor,
            allowRejoin ? "class.readmit" : "class.remove",
            "Enrollment",
            $"{classId}/{learner:D}",
            Reason(reason),
            UtcNow
        );
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return enrollment;
    }

    private async Task<TeachingClass> LoadAsync(
        Guid actor,
        long classId,
        string permission,
        CancellationToken ct
    )
    {
        await session.LockAsync($"class:{classId}", ct);
        await session.RequireAsync(actor, permission, ct);
        return await store.FindAsync(classId, ct) ?? throw Missing();
    }
}
