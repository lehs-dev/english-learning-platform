using EStudy.Application.Identity.Accounts.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Accounts.Profiles;

internal sealed class SqlAccountProfileStore(StudyDbContext db)
    : IAccountProfileStore
{
    public Task<AccountProfileResponse?> FindAsync(
        Guid accountId,
        CancellationToken ct
    ) =>
        (
            from user in db.Users.AsNoTracking()
            join state in db.AccountStates.AsNoTracking()
                on user.Id equals state.UserId
            where user.Id == accountId
            select new AccountProfileResponse(
                accountId,
                user.Email,
                state.DisplayName,
                state.AccountKind,
                state.ActivationState,
                state.IsSuspended,
                state.ActivatedAt
            )
        ).SingleOrDefaultAsync(ct);

    public async Task<bool> RenameAsync(
        Guid accountId,
        string displayName,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var state = await db.AccountStates.FindAsync([accountId], ct);
        if (state is null)
            return false;
        state.ChangeAcademicDisplayName(displayName, now);
        return true;
    }
}
