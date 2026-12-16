using EStudy.Application.Common;

namespace EStudy.Application.Identity.AccountAdministration.Mutations;

public sealed class AccountGovernanceMutationService(
    IGovernanceRoleStore roles,
    IGovernanceAccountStore accounts,
    IGovernanceMutationUnitOfWork unitOfWork,
    AccountGovernanceAuthority authority,
    GovernedSuspensionService suspensions,
    TimeProvider clock
) : IGovernanceMutations
{
    public async Task<GovernedRoleResult> CreateRoleAsync(
        string name,
        IReadOnlyList<string> permissions,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ManageRoles,
            true,
            true,
            ct
        );
        var codes = GovernanceMutationPolicy.ValidatePermissions(
            actor,
            permissions
        );
        var normalized = NormalizeName(name);
        await RequireUniqueNameAsync(normalized, null, ct);
        var role = new GovernanceRoleSnapshot(
            Guid.NewGuid(),
            name.Trim(),
            normalized,
            NewRevision(),
            false
        );
        roles.Add(role);
        AddClaims(actor, role.Id, codes);
        Audit(
            actor,
            "roles.create",
            "Role",
            role.Id,
            new Dictionary<string, object?>
            {
                ["revision"] = role.Revision,
                ["permissions"] = codes,
            }
        );
        await CommitAsync(transaction, ct);
        return new(role.Id, role.Revision!, false);
    }

    public async Task<GovernedRoleResult> UpdateRoleAsync(
        Guid roleId,
        string revision,
        string name,
        IReadOnlyList<string> permissions,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ManageRoles,
            true,
            true,
            ct
        );
        var role = await LoadRoleAsync(roleId, revision, ct);
        await RequireNotOwnRoleAsync(actor, roleId, ct);
        var claims = await ReadEditableClaimsAsync(actor, roleId, ct);
        var codes = GovernanceMutationPolicy.ValidatePermissions(
            actor,
            permissions
        );
        var normalized = NormalizeName(name);
        await RequireUniqueNameAsync(normalized, roleId, ct);
        var members = await roles.MembersAsync(roleId, ct);
        var previousCodes = claims
            .Legacy.Select(claim => claim.Value!)
            .Concat(claims.Governed)
            .ToHashSet(StringComparer.Ordinal);
        var permissionsChanged = !previousCodes.SetEquals(codes);
        if (permissionsChanged)
        {
            await roles.RemoveClaimsAsync(
                roleId,
                codes.ToHashSet(StringComparer.Ordinal),
                ct
            );
            AddClaims(
                actor,
                roleId,
                codes.Where(code =>
                    Permissions.IsRuntimeSupported(code)
                    || !previousCodes.Contains(code)
                )
            );
            await unitOfWork.AdvanceAuthorizationAsync(members, ct);
        }
        var updated = role with
        {
            Name = name.Trim(),
            NormalizedName = normalized,
            Revision = NewRevision(),
        };
        await roles.UpdateAsync(updated, ct);
        Audit(
            actor,
            "roles.update",
            "Role",
            roleId,
            new Dictionary<string, object?>
            {
                ["previousRevision"] = revision,
                ["revision"] = updated.Revision,
                ["permissions"] = codes,
                ["affectedUsers"] = permissionsChanged ? members.Count : 0,
            }
        );
        await CommitAsync(transaction, ct);
        return new(roleId, updated.Revision!, false);
    }

    public async Task<GovernedRoleResult> ArchiveRoleAsync(
        Guid roleId,
        string revision,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ManageRoles,
            true,
            true,
            ct
        );
        var role = await LoadRoleAsync(roleId, revision, ct);
        await RequireNotOwnRoleAsync(actor, roleId, ct);
        _ = await ReadEditableClaimsAsync(actor, roleId, ct);
        if (await roles.HasAnyMembersAsync(roleId, ct))
            throw GovernanceMutationErrors.Conflict(
                "identity.role_has_members",
                "A role with memberships cannot be archived."
            );
        await roles.ArchiveAsync(roleId, clock.GetUtcNow(), ct);
        var updated = role with { Revision = NewRevision(), IsArchived = true };
        await roles.UpdateAsync(updated, ct);
        Audit(
            actor,
            "roles.archive",
            "Role",
            roleId,
            new Dictionary<string, object?>
            {
                ["previousRevision"] = revision,
                ["revision"] = updated.Revision,
            }
        );
        await CommitAsync(transaction, ct);
        return new(roleId, updated.Revision!, true);
    }

    public async Task<GovernedMembershipResult> ChangeMembershipAsync(
        Guid userId,
        Guid roleId,
        string roleRevision,
        long expectedEpoch,
        bool assign,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.AssignRoles,
            true,
            true,
            ct
        );
        if (actor.UserId == userId)
            throw AccountGovernanceAuthority.Denied();
        var role = await LoadRoleAsync(roleId, roleRevision, ct);
        _ = await ReadEditableClaimsAsync(actor, roleId, ct);
        var state = await accounts.FindAsync(userId, ct)
            ?? throw GovernanceMutationErrors.Missing();
        var grants = await accounts.ReadGrantsAsync(userId, ct);
        GovernanceMutationPolicy.RequireMembershipTarget(
            actor,
            state,
            grants,
            assign
        );
        var epoch = await unitOfWork.ReadAuthorizationEpochAsync(userId, ct);
        GovernanceMutationPolicy.RequireCurrentEpoch(epoch, expectedEpoch);
        GovernanceMutationPolicy.RequireMembershipChange(
            await roles.HasMemberAsync(roleId, userId, ct),
            assign
        );
        await roles.SetMembershipAsync(roleId, userId, assign, ct);
        var updated = role with { Revision = NewRevision() };
        await roles.UpdateAsync(updated, ct);
        await unitOfWork.AdvanceAuthorizationAsync([userId], ct);
        Audit(
            actor,
            assign ? "roles.assign" : "roles.revoke",
            "Account",
            userId,
            new Dictionary<string, object?>
            {
                ["roleId"] = roleId,
                ["previousRoleRevision"] = roleRevision,
                ["roleRevision"] = updated.Revision,
                ["authorizationEpoch"] = checked(epoch + 1),
            }
        );
        await CommitAsync(transaction, ct);
        return new(roleId, updated.Revision!, userId, checked(epoch + 1));
    }

    public async Task<GovernedSuspensionResult> ChangeSuspensionAsync(
        Guid userId,
        Guid revision,
        bool suspend,
        string reason,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            suspend ? Permissions.SuspendUsers : Permissions.ReinstateUsers,
            false,
            false,
            ct
        );
        var result = await suspensions.StageAsync(
            actor,
            userId,
            revision,
            suspend,
            reason,
            ct
        );
        await CommitAsync(transaction, ct);
        return result;
    }

    private async Task<GovernanceRoleSnapshot> LoadRoleAsync(
        Guid roleId,
        string revision,
        CancellationToken ct
    )
    {
        var role = await roles.FindAsync(roleId, ct)
            ?? throw GovernanceMutationErrors.Missing();
        GovernanceMutationPolicy.RequireEditableRole(
            role,
            revision,
            roles.NormalizeName("Learner"),
            roles.NormalizeName(PortalRoles.PartnerTeacher)
        );
        return role;
    }

    private async Task RequireNotOwnRoleAsync(
        CurrentGovernanceActor actor,
        Guid roleId,
        CancellationToken ct
    )
    {
        if (await roles.HasMemberAsync(roleId, actor.UserId, ct))
            throw AccountGovernanceAuthority.Denied();
    }

    private async Task<GovernanceRoleClaims> ReadEditableClaimsAsync(
        CurrentGovernanceActor actor,
        Guid roleId,
        CancellationToken ct
    )
    {
        var claims = await roles.ReadClaimsAsync(roleId, ct);
        GovernanceMutationPolicy.RequireEditableClaims(actor, claims);
        return claims;
    }

    private string NormalizeName(string name) =>
        GovernanceMutationPolicy.ValidateName(
            name,
            roles.NormalizeName(name?.Trim() ?? string.Empty),
            roles.NormalizeName("Learner"),
            roles.NormalizeName(PortalRoles.PartnerTeacher)
        );

    private async Task RequireUniqueNameAsync(
        string normalized,
        Guid? except,
        CancellationToken ct
    )
    {
        if (await roles.NameExistsAsync(normalized, except, ct))
            throw GovernanceMutationErrors.Conflict(
                "identity.role_name_taken",
                "Role name is already reserved."
            );
    }

    private void AddClaims(
        CurrentGovernanceActor actor,
        Guid roleId,
        IEnumerable<string> codes
    )
    {
        foreach (var code in codes)
            if (Permissions.IsRuntimeSupported(code))
                roles.AddRuntimeClaim(roleId, code);
            else
                roles.AddGovernedGrant(
                    roleId,
                    code,
                    actor.UserId,
                    clock.GetUtcNow()
                );
    }

    private void Audit(
        CurrentGovernanceActor actor,
        string action,
        string type,
        Guid target,
        IReadOnlyDictionary<string, object?> details
    ) =>
        unitOfWork.AddAudit(
            new(
                actor.UserId,
                action,
                type,
                target,
                clock.GetUtcNow(),
                Guid.NewGuid(),
                details
            )
        );

    private async Task CommitAsync(
        IApplicationTransaction transaction,
        CancellationToken ct
    )
    {
        await unitOfWork.SaveChangesAsync(ct);
        await authority.RequireLastEligibleAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static string NewRevision() => Guid.NewGuid().ToString("D");
}
