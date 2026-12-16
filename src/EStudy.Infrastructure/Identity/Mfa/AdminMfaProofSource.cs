using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class AdminMfaProofSource(
    StudyDbContext db,
    MfaSessionContext session,
    TimeProvider clock
) : IGovernanceProofSource
{
    public async Task<GovernanceSessionProof?> ReadCurrentAsync(
        CancellationToken ct
    )
    {
        var current = await session.ReadAsync();
        if (current is null || current.ExpiresAt <= clock.GetUtcNow())
            return null;
        var row = await db.Set<AdminMfaSession>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.SessionId == current.SessionId
                    && x.UserId == current.UserId,
                ct
            );
        if (
            row is null
            || row.RevokedAt is not null
            || row.SecurityStamp != current.Stamp
            || row.ProofIssuedAt is not { } issued
            || row.ProofExpiresAt is not { } expires
            || expires > current.ExpiresAt
            || expires <= clock.GetUtcNow()
        )
            return null;
        return new(
            current.UserId,
            current.SessionId,
            row.SecurityStamp,
            row.AuthorizationEpoch,
            issued,
            expires,
            row.StepUpAt
        );
    }
}
