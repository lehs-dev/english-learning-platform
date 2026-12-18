using System.Security.Cryptography;
using System.Text;
using EStudy.Application.Common;
using EStudy.Domain.Classroom;

namespace EStudy.Application.Classroom;

public sealed class AdmissionService(
    IPlatformSession session,
    IClassroomStore classes,
    ClassroomService service,
    IEnrollmentQueries queries,
    TimeProvider clock
)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task<TeachingClass> Load(
        Guid actor,
        long id,
        bool owner,
        CancellationToken ct
    )
    {
        await session.LockAsync($"class:{id}", ct);
        await session.RequireAsync(
            actor,
            owner ? "class.manage.own" : "class.join",
            ct
        );
        var row = await classes.FindAsync(id, ct) ?? throw Missing();
        if (owner)
            row.RequireOwner(actor);
        return row;
    }

    public async Task RequireEnrollmentAsync(
        Guid actor,
        long id,
        long enrollment,
        bool leaving,
        CancellationToken ct
    )
    {
        var row = await Load(actor, id, false, ct);
        var current = (
            await queries.AdmissionsAsync(actor, id, ct)
        ).SingleOrDefault();
        if (
            current?.Id != enrollment
            || (
                leaving
                    ? current.State != "Left"
                    : current.State is not ("Active" or "Pending")
            )
        )
            throw new UseCaseException(
                409,
                "class.enrollment_changed",
                "Check current enrollment."
            );
        if (
            !leaving
            && row.EffectiveState(
                await classes.CurrentAsync(id, ct),
                await classes.TeacherActiveAsync(row.TeacherId, ct)
            )
                is not ("Open" or "Closed")
        )
            throw Missing();
    }

    public async Task RequireIssuerAsync(
        Guid actor,
        long id,
        CancellationToken ct
    )
    {
        await Load(actor, id, true, ct);
        if ((await queries.PolicyAsync(id, ct)).JoinMode != "Code")
            throw Missing();
    }

    public async Task<string> IssueAsync(
        Guid actor,
        long id,
        byte[] stamp,
        CancellationToken ct
    )
    {
        var row = await Load(actor, id, true, ct);
        PlatformConcurrency.Check(row.Stamp, stamp);
        if ((await queries.PolicyAsync(id, ct)).JoinMode != "Code")
            throw Missing();
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        await queries.SetPolicyAsync(
            id,
            "Code",
            SHA256.HashData(Encoding.UTF8.GetBytes(code)),
            ct
        );
        return code;
    }

    public async Task<Admission> EnrollAsync(
        Guid actor,
        long id,
        string? code,
        CancellationToken ct
    )
    {
        var row = await Load(actor, id, false, ct);
        if (row.TeacherId == actor)
            throw new UseCaseException(
                403,
                "access.denied",
                "Teachers cannot enroll in their own classes."
            );
        if (
            row.EffectiveState(
                await classes.CurrentAsync(id, ct),
                await classes.TeacherActiveAsync(row.TeacherId, ct)
            ) != "Open"
        )
            throw Missing();
        var current = (
            await queries.AdmissionsAsync(actor, id, ct)
        ).SingleOrDefault();
        if (current?.State is "Active" or "Removed" or "Pending")
            throw new UseCaseException(
                409,
                "resource.invalid_state",
                "Check current enrollment."
            );
        var policy = await queries.PolicyAsync(id, ct);
        if (
            policy.JoinMode == "Code"
            && (
                policy.Hash == null
                || code == null
                || !CryptographicOperations.FixedTimeEquals(
                    policy.Hash,
                    SHA256.HashData(Encoding.UTF8.GetBytes(code))
                )
            )
        )
            throw new UseCaseException(
                422,
                "class.invalid_join_code",
                "Check the class code."
            );
        var pending = policy.JoinMode == "Approval";
        var now = Now;
        if (pending)
            await service.RequireMaterialAsync(id, true, ct);
        else
            await service.JoinAsync(actor, id, ct);
        return await queries.RecordAsync(
            id,
            actor,
            pending ? "Pending" : "Active",
            now,
            true,
            ct
        );
    }

    public async Task<Admission> LeaveAsync(
        Guid actor,
        long id,
        long enrollment,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await Load(actor, id, false, ct);
        var current = (
            await queries.AdmissionsAsync(actor, id, ct)
        ).SingleOrDefault() ?? throw Missing();
        if (current.Id != enrollment || current.State != "Active")
            throw new UseCaseException(
                409,
                "class.enrollment_changed",
                "Check current enrollment."
            );
        PlatformConcurrency.Check(current.Stamp, stamp);
        var row = await classes.EnrollmentAsync(id, actor, ct)
            ?? throw Missing();
        await service.LeaveAsync(actor, id, row.Stamp, ct);
        return await queries.RecordAsync(id, actor, "Left", Now, false, ct);
    }

    public async Task<Admission> DecideAsync(
        Guid actor,
        long id,
        Guid peer,
        string action,
        string? reason,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await Load(actor, id, true, ct);
        var current = (
            await queries.AdmissionsAsync(peer, id, ct)
        ).SingleOrDefault() ?? throw Missing();
        PlatformConcurrency.Check(current.Stamp, stamp);
        var next = (action, current.State) switch
        {
            ("Approve", "Pending") => "Active",
            ("Reject", "Pending") => "Rejected",
            ("Remove", "Active") => "Removed",
            ("AllowRejoin", "Removed") => "Readmitted",
            _ => throw new UseCaseException(
                409,
                "resource.invalid_state",
                "Invalid enrollment decision."
            ),
        };
        if (next == "Active")
            await service.JoinAsync(peer, id, ct);
        if (next is "Removed" or "Readmitted")
        {
            var row = await classes.EnrollmentAsync(id, peer, ct)
                ?? throw Missing();
            await service.ModerateAsync(
                actor,
                id,
                peer,
                row.Stamp,
                next == "Readmitted",
                reason ?? action,
                ct
            );
        }
        return await queries.RecordAsync(id, peer, next, Now, false, ct);
    }

    private static UseCaseException Missing() =>
        new(404, "content.not_found", "Class unavailable.");
}
