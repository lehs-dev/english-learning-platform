using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Application.SelfStudy;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Accounts.Provisioning;

internal sealed class IdentityAccountLockoutStore(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users
) : IAccountLockoutStore
{
    private readonly Dictionary<Guid, IdentityUser<Guid>> loadedUsers = [];

    public async Task<AccountAccessSnapshot?> FindStateAsync(
        Guid accountId,
        CancellationToken ct
    )
    {
        var state = await db.AccountStates.SingleOrDefaultAsync(
            account => account.UserId == accountId,
            ct
        );
        return state is null
            ? null
            : new(
                state.UserId,
                state.AccountKind,
                state.ActivationState,
                state.IsSuspended,
                state.Rev
            );
    }

    public async Task<AccountLockoutSnapshot?> FindLockoutAsync(
        Guid accountId,
        CancellationToken ct
    )
    {
        var user = await users.FindByIdAsync(accountId.ToString());
        if (user is null)
            return null;
        loadedUsers[accountId] = user;
        return new(user.LockoutEnd, user.AccessFailedCount);
    }

    public async Task<bool> ResetFailedAttemptsAsync(
        Guid accountId,
        CancellationToken ct
    ) =>
        (
            await users.ResetAccessFailedCountAsync(
                await RequireUserAsync(accountId)
            )
        ).Succeeded;

    public async Task<bool> ClearLockoutAsync(
        Guid accountId,
        CancellationToken ct
    ) =>
        (
            await users.SetLockoutEndDateAsync(
                await RequireUserAsync(accountId),
                null
            )
        ).Succeeded;

    public async Task<Guid> RecordChangeAsync(
        Guid accountId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var state = await db.AccountStates.FindAsync([accountId], ct)
            ?? throw SelfStudyErrors.Missing();
        state.RecordAcademicAccountChange(now);
        return state.Rev;
    }

    private async Task<IdentityUser<Guid>> RequireUserAsync(Guid accountId) =>
        loadedUsers.GetValueOrDefault(accountId)
        ?? await users.FindByIdAsync(accountId.ToString())
        ?? throw SelfStudyErrors.Missing();
}
