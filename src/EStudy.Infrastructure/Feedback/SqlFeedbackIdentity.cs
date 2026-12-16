using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Feedback;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Feedback;

internal sealed class SqlFeedbackIdentity(
    StudyDbContext db,
    MfaSessionContext session
) : IFeedbackIdentity
{
    public Task<MfaSessionIdentity?> ReadSessionAsync() => session.ReadAsync();

    public Task<bool> MatchesSecurityStampAsync(
        Guid userId,
        string stamp,
        CancellationToken ct
    ) =>
        db.Users.AnyAsync(
            user => user.Id == userId && user.SecurityStamp == stamp,
            ct
        );

    public Task<bool> IsEligibleTeacherAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        TeacherAccessQuery
            .EligibleTeachers(db, Permissions.ManageOwnTeacherRelationships)
            .ContainsAsync(userId, ct);

    public async Task<FeedbackModeratorAccount?> FindModeratorAccountAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(row => row.UserId == userId, ct);
        var user = await db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == userId, ct);
        return state is null || user is null
            ? null
            : new(
                state.AccountKind,
                state.ActivationState,
                state.IsSuspended,
                user.EmailConfirmed,
                user.PasswordHash != null,
                user.LockoutEnabled,
                user.LockoutEnd
            );
    }
}
