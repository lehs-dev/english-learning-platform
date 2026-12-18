using EStudy.Application.Common;
using EStudy.Application.Identity.V2;

namespace EStudy.Application.Identity.Profiles;

public sealed class WorkspaceService(
    IWorkspaceStore store,
    IPlatformSession session,
    IProfileStore profiles,
    IV2IdentityStore identity,
    TimeProvider clock
)
{
    public async Task<string?> AlternativeAsync(
        V2IdentitySnapshot user,
        CancellationToken ct
    )
    {
        if (
            user.AccountKind is not ("Learner" or "Teacher")
            || (await profiles.TeacherAsync(user.UserId, ct))?.State != "Active"
        )
            return null;
        return user.AccountKind == "Teacher" ? "Learner" : "Teacher";
    }

    public async Task ChangeAsync(
        V2IdentitySnapshot user,
        string destination,
        byte[] stamp,
        CancellationToken ct
    )
    {
        var actor = user.UserId;
        await session.LockAsync($"learner:{actor:D}", ct);
        PlatformConcurrency.Check(user.Stamp, stamp);
        if (await AlternativeAsync(user, ct) != destination)
            throw new UseCaseException(
                403,
                "access.denied",
                "An approved teacher profile is required."
            );
        await store.ChangeAsync(actor, destination, stamp, ct);
        session.Audit(
            actor,
            "workspace.switch",
            "Account",
            actor.ToString(),
            destination,
            clock.GetUtcNow().UtcDateTime
        );
        await session.SaveAsync(ct);
        var next = await identity.ReadAsync(actor, ct);
        if (
            next?.AccountKind != destination
            || next.SecurityStamp == user.SecurityStamp
        )
            throw new UseCaseException(
                409,
                "resource.changed",
                "Refresh this workspace."
            );
        await identity.SignInAsync(next, false, ct);
    }
}
