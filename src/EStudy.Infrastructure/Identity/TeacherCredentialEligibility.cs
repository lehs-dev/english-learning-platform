using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal static class TeacherCredentialEligibility
{
    internal static async Task<bool> IsEligibleAsync(
        StudyDbContext db,
        IdentityUser<Guid> user,
        AccountState state,
        CancellationToken ct
    ) =>
        state.AccountKind == "Teacher"
        && state.ActivationState == "Active"
        && state.ActivatedAt.HasValue
        && !state.IsSuspended
        && !string.IsNullOrWhiteSpace(user.PasswordHash)
        && !string.IsNullOrWhiteSpace(user.SecurityStamp)
        && await db.Set<TeacherAccountLink>()
            .AnyAsync(x => x.TeacherId == user.Id, ct)
        && !(
            await CurrentIdentityGrants.ReadGovernanceAsync(db, user.Id, ct)
        ).Contains(Permissions.AdminAccess);
}
