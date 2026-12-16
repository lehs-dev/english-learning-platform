using EStudy.Application.Identity;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Teachers.Partnership;

internal sealed class SqlTeacherPartnershipAccounts(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users
) : ITeacherPartnershipAccounts
{
    public async Task<AccountAccessSnapshot?> ReadAccessAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        await db
            .AccountStates.AsNoTracking()
            .Where(account => account.UserId == userId)
            .Select(account => new AccountAccessSnapshot(
                account.UserId,
                account.AccountKind,
                account.ActivationState,
                account.IsSuspended,
                account.Rev
            ))
            .SingleOrDefaultAsync(ct);

    public async Task<AccountAccessSnapshot?> LoadForUpdateAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var state = await db.AccountStates.SingleOrDefaultAsync(
            account => account.UserId == userId,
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

    public Task<TeacherAccountLink?> FindLearnerLinkAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db.Set<TeacherAccountLink>()
            .AsNoTracking()
            .SingleOrDefaultAsync(link => link.LearnerId == learnerId, ct);

    public Task<TeacherAccountLink?> FindTeacherLinkAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        db.Set<TeacherAccountLink>()
            .AsNoTracking()
            .SingleOrDefaultAsync(link => link.TeacherId == teacherId, ct);

    public void AddPendingTeacher(PendingTeacherAccount account)
    {
        db.Users.Add(
            new IdentityUser<Guid>
            {
                Id = account.Id,
                UserName = account.UserName,
                NormalizedUserName = users.NormalizeName(account.UserName),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                ConcurrencyStamp = Guid.NewGuid().ToString("D"),
                LockoutEnabled = true,
                EmailConfirmed = false,
            }
        );
        var state = AccountState.NewTeacher(account.Id, account.CreatedAt);
        if (account.DisplayName is not null)
            state.ChangeAcademicDisplayName(
                account.DisplayName,
                account.CreatedAt
            );
        db.AccountStates.Add(state);
        db.Set<TeacherAccountLink>()
            .Add(new(account.LearnerId, account.Id, account.CreatedAt));
        db.UserRoles.Add(
            new IdentityUserRole<Guid>
            {
                UserId = account.Id,
                RoleId = account.RoleId,
            }
        );
    }

    public async Task<Guid> ActivateAsync(
        Guid teacherId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var state = await db.AccountStates.FindAsync([teacherId], ct)
            ?? throw TeacherPartnershipErrors.Missing();
        state.ActivateTeacher(now);
        return state.Rev;
    }

    public async Task<Guid> RenewActivationAsync(
        Guid teacherId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var state = await db.AccountStates.FindAsync([teacherId], ct)
            ?? throw TeacherPartnershipErrors.Missing();
        state.RenewTeacherActivation(now);
        return state.Rev;
    }

    public Task<TeacherNoticeView[]> NoticesAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db.Set<TeacherPartnershipNotice>()
            .AsNoTracking()
            .Where(notice => notice.LearnerId == learnerId)
            .OrderByDescending(notice => notice.OccurredAt)
            .ThenBy(notice => notice.Id)
            .Take(20)
            .Select(notice => new TeacherNoticeView(
                notice.Id,
                notice.Kind,
                notice.OccurredAt
            ))
            .ToArrayAsync(ct);
}
