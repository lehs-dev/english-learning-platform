using EStudy.Application.Identity.Access;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Access;

internal sealed class SqlIdentityAccountFacts(StudyDbContext db)
    : IIdentityAccountFacts
{
    public async Task<AccountEligibilityState?> ReadStateAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        IdentityCredentialProjection.From(
            await db
                .AccountStates.AsNoTracking()
                .SingleOrDefaultAsync(state => state.UserId == userId, ct)
        );

    public async Task<AccountEligibilityState?> LoadStateAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        IdentityCredentialProjection.From(
            await db.AccountStates.FindAsync([userId], ct)
        );

    public Task<bool> HasTeacherLinkAsync(Guid userId, CancellationToken ct) =>
        db.Set<TeacherAccountLink>()
            .AnyAsync(link => link.TeacherId == userId, ct);

    public async Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) => await CurrentIdentityGrants.ReadGovernanceAsync(db, userId, ct);
}
