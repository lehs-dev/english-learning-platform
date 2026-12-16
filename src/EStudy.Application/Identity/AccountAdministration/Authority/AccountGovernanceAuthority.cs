using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed class AccountGovernanceAuthority(
    IGovernanceAuthorityStore store,
    IGovernanceProofSource proofSource,
    TimeProvider clock
)
{
    public async Task<CurrentGovernanceActor> RequireAsync(
        string permission,
        bool superAdmin,
        bool stepUp,
        CancellationToken ct
    )
    {
        store.RequireTransaction();

        var now = clock.GetUtcNow();
        var proof = await proofSource.ReadCurrentAsync(ct);
        if (
            proof is null
            || proof.UserId == Guid.Empty
            || proof.SessionId == Guid.Empty
            || proof.IssuedAt > now
            || proof.ExpiresAt <= now
            || proof.ExpiresAt > proof.IssuedAt.AddHours(8)
        )
            throw Denied();

        var account = await store.FindAccountAsync(proof.UserId, ct);
        if (
            account is null
            || !EligibleCredentials(account)
            || account.IsSuspended
            || account.LockoutEnabled && account.LockoutEnd > now
            || !string.Equals(
                account.SecurityStamp,
                proof.SecurityStamp,
                StringComparison.Ordinal
            )
            || account.AuthorizationEpoch != proof.AuthorizationEpoch
        )
            throw Denied();

        var grants = await store.ReadGrantsAsync(account.UserId, ct);
        var structural = AccountAuthorizationPolicy.IsStructuralSuperAdmin(
            grants,
            true,
            false,
            true
        );
        if (
            !grants.Contains(Permissions.AdminAccess)
            || !grants.Contains(permission)
            || superAdmin && !structural
        )
            throw Denied();

        var actor = new CurrentGovernanceActor(
            account.UserId,
            grants,
            account.Scopes,
            structural,
            proof
        );
        if (stepUp)
            RequireStepUp(actor);
        return actor;
    }

    public void RequireStepUp(CurrentGovernanceActor actor)
    {
        var now = clock.GetUtcNow();
        if (
            actor.Proof.StepUpAt is not { } at
            || at < actor.Proof.IssuedAt
            || at > now
            || at.AddMinutes(5) <= now
        )
            throw new UseCaseException(
                403,
                "identity.step_up_required",
                "Recent privileged verification is required."
            );
    }

    public async Task RequireLastEligibleAsync(CancellationToken ct)
    {
        var candidates = await store.ReadAdministratorCandidatesAsync(ct);
        foreach (var candidate in candidates)
        {
            if (!EligibleCredentials(candidate))
                continue;
            var grants = await store.ReadGrantsAsync(candidate.UserId, ct);
            if (
                AccountAuthorizationPolicy.IsStructuralSuperAdmin(
                    grants,
                    true,
                    false,
                    true
                )
            )
                return;
        }
        AccountAuthorizationPolicy.RequireLastStructuralSuperAdmin(0);
    }

    private static bool EligibleCredentials(
        GovernanceAuthorityAccount account
    ) =>
        account.ActivationState == "Active"
        && account.ActivatedAt is not null
        && account.HasCredentials
        && account.AccountKind != "Teacher"
        && account.EmailConfirmed;

    public static UseCaseException Denied() =>
        new(
            403,
            "identity.governance_forbidden",
            "Current governance authority is required."
        );
}
