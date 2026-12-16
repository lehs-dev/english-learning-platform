using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Accounts.Provisioning;

internal sealed class IdentityAccountProvisioningQueries(
    StudyDbContext db,
    RoleManager<IdentityRole<Guid>> roles
) : IAccountProvisioningQueries
{
    public async Task<AccountRoleSnapshot?> FindRoleAsync(
        string roleName,
        CancellationToken ct
    )
    {
        var role = await roles.FindByNameAsync(roleName);
        if (role is null)
            return null;
        var claims = await roles.GetClaimsAsync(role);
        return new(
            role.Id,
            await db.Set<RoleGovernanceState>()
                .AnyAsync(
                    state =>
                        state.RoleId == role.Id && state.ArchivedAt != null,
                    ct
                ),
            claims.Count,
            claims
                .Where(claim => claim.Type == "permission")
                .Select(claim => claim.Value)
                .ToHashSet(StringComparer.Ordinal),
            await db.Set<GovernedRoleGrant>()
                .AnyAsync(grant => grant.RoleId == role.Id, ct)
        );
    }

    public async Task<TeacherLearnerLinkSnapshot> ReadTeacherLearnerLinkAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        var state = await db
            .AccountStates.AsNoTracking()
            .Where(account => account.UserId == learnerId)
            .Select(account => new AccountAccessSnapshot(
                account.UserId,
                account.AccountKind,
                account.ActivationState,
                account.IsSuspended,
                account.Rev
            ))
            .SingleOrDefaultAsync(ct);
        var linked = await db.Set<TeacherAccountLink>()
            .AnyAsync(link => link.LearnerId == learnerId, ct);
        var applications = await db.Set<TeacherApplication>()
            .Where(application => application.ApplicantLearnerId == learnerId)
            .Select(application => application.Status)
            .ToArrayAsync(ct);
        return new(state, linked, applications);
    }
}
