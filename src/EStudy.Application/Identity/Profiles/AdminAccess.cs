using System.Security.Cryptography;
using EStudy.Application.Common;
using EStudy.Application.Identity.V2;
using EStudy.Domain.Identity.Profiles;

namespace EStudy.Application.Identity.Profiles;

public sealed class AdminAccess(
    IPlatformSession session,
    IAdminInvitations store,
    IAdminDelivery mail,
    IProfileStore profiles,
    IManagementQueries groups,
    IPlatformCredentials credentials,
    TimeProvider clock
)
{
    DateTime Now => clock.GetUtcNow().UtcDateTime;

    static string Digest(string token) =>
        Convert.ToHexString(
            SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token))
        );

    async Task RequireAsync(Guid actor, CancellationToken ct)
    {
        await session.LockAsync("platform:groups", ct);
        foreach (
            var permission in new[]
            {
                "admin.access",
                "roles.manage",
                "accounts.manage",
            }
        )
            await session.RequireAsync(actor, permission, ct);
    }

    public async Task<List<AdminInvitation>> PendingAsync(
        Guid actor,
        CancellationToken ct
    )
    {
        await RequireAsync(actor, ct);
        return await store.PendingAsync(ct);
    }

    public async Task InviteAsync(
        Guid actor,
        string email,
        string handle,
        string name,
        long groupId,
        CancellationToken ct
    )
    {
        await RequireAsync(actor, ct);
        email = V2IdentityValidation.Email(email);
        var group = (await groups.GroupsAsync(ct)).SingleOrDefault(x =>
            x.Id == groupId && x.Permissions.Contains("admin.access")
        )
            ?? throw new UseCaseException(
                422,
                "validation.failed",
                "Select a group with admin access."
            );
        foreach (var code in group.Permissions)
            await session.RequireAsync(actor, code, ct);
        if ((await store.PendingAsync(ct)).Any(x => x.Email == email))
            throw new UseCaseException(
                409,
                "resource.invalid_state",
                "Invitation already sent."
            );
        var token =
            "invite-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var entry = new AdminInvitation(
            0,
            actor,
            email,
            V2IdentityValidation.Handle(handle),
            V2IdentityValidation.DisplayName(name),
            group.Id,
            group.Stamp,
            Digest(token),
            Now.AddMinutes(30)
        );
        await store.SaveAsync(entry, ct);
        session.Audit(
            actor,
            "admin.invite",
            "Group",
            group.Id.ToString(),
            null,
            Now
        );
        await session.SaveAsync(ct);
        await mail.SendInviteAsync(email, token, ct);
    }

    public async Task RevokeAsync(Guid actor, long id, CancellationToken ct)
    {
        await RequireAsync(actor, ct);
        await store.RemoveAsync(id, ct);
        session.Audit(
            actor,
            "admin.revoke",
            "Invitation",
            id.ToString(),
            null,
            Now
        );
        await session.SaveAsync(ct);
    }

    public async Task AcceptAsync(
        string token,
        string password,
        CancellationToken ct
    )
    {
        await session.LockAsync("platform:groups", ct);
        var hash = Digest(token);
        var invite = (await store.PendingAsync(ct)).SingleOrDefault(x =>
            x.Digest == hash
        )
            ?? throw new UseCaseException(
                422,
                "auth.invalid_token",
                "Invalid invitation."
            );
        await RequireAsync(invite.Inviter, ct);
        var group = (await groups.GroupsAsync(ct)).Single(x =>
            x.Id == invite.GroupId
        );
        PlatformConcurrency.Check(group.Stamp, invite.GroupStamp);
        foreach (var code in group.Permissions)
            await session.RequireAsync(invite.Inviter, code, ct);
        var id = Guid.NewGuid();
        var profile = AccountProfile.ProvisionAdmin(
            id,
            invite.Handle,
            invite.DisplayName,
            Now
        );
        await credentials.CreateAsync(
            id,
            invite.Email,
            V2IdentityValidation.Password(password),
            ct,
            true
        );
        profiles.Add(profile);
        await session.SaveAsync(ct);
        await groups.AssignAsync(id, [group.Id], ct);
        await store.RemoveAsync(invite.Id, ct);
        session.Audit(
            invite.Inviter,
            "admin.accept",
            "Account",
            id.ToString("D"),
            null,
            Now
        );
        await session.SaveAsync(ct);
    }
}
