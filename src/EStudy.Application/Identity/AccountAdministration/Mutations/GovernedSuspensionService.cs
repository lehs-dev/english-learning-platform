using EStudy.Application.Identity.Administration;

namespace EStudy.Application.Identity.AccountAdministration.Mutations;

/// <summary>Stages an authorized suspension inside the caller's governance transaction.</summary>
public sealed class GovernedSuspensionService(
    IGovernanceAccountStore accounts,
    IGovernanceMutationUnitOfWork unitOfWork,
    AccountGovernanceAuthority authority,
    TimeProvider clock
)
{
    public async Task<GovernedSuspensionResult> StageAsync(
        CurrentGovernanceActor actor,
        Guid userId,
        Guid revision,
        bool suspend,
        string reason,
        CancellationToken ct
    )
    {
        await unitOfWork.RequireHeldAsync(ct);
        if (actor.UserId == userId)
            throw AccountGovernanceAuthority.Denied();
        var kind = await accounts.ReadKindAsync(userId, ct)
            ?? throw GovernanceMutationErrors.Missing();
        if (kind == "Learner")
            await unitOfWork.AcquireStudyDayAsync(userId, ct);
        var state = await accounts.FindAsync(userId, ct)
            ?? throw GovernanceMutationErrors.Missing();
        if (!await accounts.UserExistsAsync(userId, ct))
            throw GovernanceMutationErrors.Missing();
        var grants = await accounts.ReadGrantsAsync(userId, ct);
        if (
            !AccountAuthorizationPolicy.CanManageAccount(
                actor.Grants,
                actor.StructuralSuperAdmin,
                actor.Scopes,
                grants,
                state.AccountKind,
                suspend,
                false
            )
        )
            throw GovernanceMutationErrors.Missing();
        if (
            state.AccountKind == "Admin"
            || grants.Contains(Permissions.AdminAccess)
        )
            authority.RequireStepUp(actor);
        var epoch = await unitOfWork.ReadAuthorizationEpochAsync(userId, ct);
        var now = clock.GetUtcNow();
        AccountSuspensionPolicy.Validate(
            actor.UserId,
            userId,
            state.Revision,
            revision,
            state.IsSuspended,
            suspend,
            reason
        );
        var nextRevision = await accounts.StageSuspensionAsync(
            actor.UserId,
            userId,
            revision,
            suspend,
            reason,
            now,
            ct
        );
        await unitOfWork.AdvanceAuthorizationAsync([userId], ct);
        var eventId = accounts.AddSuspensionEvent(
            actor.UserId,
            userId,
            suspend,
            reason,
            revision,
            nextRevision,
            now
        );
        unitOfWork.AddAudit(
            new(
                actor.UserId,
                suspend ? Permissions.SuspendUsers : Permissions.ReinstateUsers,
                "Account",
                userId,
                clock.GetUtcNow(),
                Guid.NewGuid(),
                new Dictionary<string, object?>
                {
                    ["eventId"] = eventId,
                    ["previousRevision"] = revision,
                    ["revision"] = nextRevision,
                    ["authorizationEpoch"] = checked(epoch + 1),
                }
            )
        );
        return new(userId, nextRevision, suspend, checked(epoch + 1));
    }
}
