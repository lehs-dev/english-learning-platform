using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.Administration;
using EStudy.Application.SelfStudy;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Administration;

internal sealed class IdentityAccountAdministrationStore(
    StudyDbContext database,
    UserManager<IdentityUser<Guid>> users
) : IAccountAdministrationStore
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken cancellationToken
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(
                database,
                cancellationToken
            )
        );

    public async Task<AccountAdministrationSnapshot> GetAsync(
        Guid accountId,
        CancellationToken cancellationToken
    )
    {
        var state = await database.AccountStates.FindAsync(
            [accountId],
            cancellationToken
        ) ?? throw SelfStudyErrors.Missing();
        _ = await RequireUserAsync(accountId);
        return new(
            state.UserId,
            state.AccountKind,
            state.ActivationState,
            state.IsSuspended,
            state.Rev
        );
    }

    public async Task<AdministratorScopeSnapshot> GetAdministratorScopeAsync(
        Guid accountId,
        CancellationToken cancellationToken
    )
    {
        var user = await RequireUserAsync(accountId);
        var roles = await users.GetRolesAsync(user);
        return new(
            await GovernanceBootstrapState.IsInitializedAsync(
                database,
                cancellationToken
            ),
            roles.ToArray(),
            await CurrentIdentityGrants.ReadGovernanceAsync(
                database,
                accountId,
                cancellationToken
            )
        );
    }

    public Task<bool> HasOtherActiveAdministratorAsync(
        Guid accountId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    ) =>
        (
            from state in database.AccountStates.AsNoTracking()
            join user in database.Users.AsNoTracking()
                on state.UserId equals user.Id
            join membership in database.UserRoles
                on user.Id equals membership.UserId
            join role in database.Roles on membership.RoleId equals role.Id
            where
                user.Id != accountId
                && state.AccountKind == "Admin"
                && state.ActivationState == "Active"
                && !state.IsSuspended
                && user.EmailConfirmed
                && (
                    !user.LockoutEnabled
                    || user.LockoutEnd == null
                    || user.LockoutEnd <= now
                )
                && role.Name == PortalRoles.Administrator
                && !database
                    .Set<RoleGovernanceState>()
                    .Any(status =>
                        status.RoleId == role.Id && status.ArchivedAt != null
                    )
            select user.Id
        ).AnyAsync(cancellationToken);

    public Task<bool> HasTeacherPartnershipAsync(
        Guid accountId,
        CancellationToken cancellationToken
    ) =>
        database
            .Set<TeacherDecisionReceipt>()
            .AnyAsync(
                receipt => receipt.TeacherId == accountId,
                cancellationToken
            );

    public async Task<bool> IsInRoleAsync(
        Guid accountId,
        string role,
        CancellationToken cancellationToken
    ) => await users.IsInRoleAsync(await RequireUserAsync(accountId), role);

    public async Task SaveSuspensionAsync(
        Guid actorId,
        Guid accountId,
        ChangeAccountSuspensionRequest request,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var state = await database.AccountStates.FindAsync(
            [accountId],
            cancellationToken
        ) ?? throw SelfStudyErrors.Missing();
        var user = await RequireUserAsync(accountId);
        var prior = state.IsSuspended;
        state.ChangeSuspension(
            actorId,
            request.Revision,
            request.Suspend,
            request.Reason,
            now
        );
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded)
            throw AccountAdministrationErrors.Changed();
        database
            .Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    "academic.account.suspension",
                    "Account",
                    accountId,
                    now,
                    state.Rev,
                    new
                    {
                        suspendedBefore = prior,
                        suspendedAfter = state.IsSuspended,
                        reason = request.Reason.Trim(),
                    }
                )
            );
        await AuthorizationEpochs.AdvanceAsync(
            database,
            [accountId],
            cancellationToken
        );
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAuthoringRoleAsync(
        Guid actorId,
        Guid accountId,
        string role,
        bool grantedBefore,
        bool grant,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var state = await database.AccountStates.FindAsync(
            [accountId],
            cancellationToken
        ) ?? throw SelfStudyErrors.Missing();
        var user = await RequireUserAsync(accountId);
        var result = grantedBefore
            ? await users.RemoveFromRoleAsync(user, role)
            : await users.AddToRoleAsync(user, role);
        if (
            !result.Succeeded
            || !(await users.UpdateSecurityStampAsync(user)).Succeeded
        )
            throw AccountAdministrationErrors.Changed();
        state.RecordAcademicAccountChange(now);
        await AuthorizationEpochs.AdvanceAsync(
            database,
            [accountId],
            cancellationToken
        );
        database
            .Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    "academic.teacher.authoring",
                    "Account",
                    accountId,
                    now,
                    state.Rev,
                    new
                    {
                        role,
                        grantedBefore,
                        grantedAfter = grant,
                    }
                )
            );
        await database.SaveChangesAsync(cancellationToken);
    }

    private async Task<IdentityUser<Guid>> RequireUserAsync(Guid accountId) =>
        await users.FindByIdAsync(accountId.ToString())
        ?? throw SelfStudyErrors.Missing();
}
