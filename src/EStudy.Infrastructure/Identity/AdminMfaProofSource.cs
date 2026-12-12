using System.Security.Claims;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

public static class MfaSessionClaim
{
    public const string Type = "estudy.session";
}

internal sealed record MfaSessionIdentity(Guid UserId, Guid SessionId, string Stamp, DateTimeOffset ExpiresAt);

internal sealed class MfaSessionContext(IHttpContextAccessor http, IOptions<IdentityOptions> options)
{
    internal async Task<MfaSessionIdentity?> ReadAsync()
    {
        var context = http.HttpContext;
        if (context is null)
            return null;
        // Read the authenticated application ticket, not arbitrary claims or headers.
        var ticket = await context.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        var principal = ticket.Principal;
        var names = options.Value.ClaimsIdentity;
        if (!ticket.Succeeded || principal?.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(principal.FindFirstValue(names.UserIdClaimType), out var userId) || userId == Guid.Empty ||
            !Guid.TryParse(principal.FindFirstValue(MfaSessionClaim.Type), out var sessionId) || sessionId == Guid.Empty ||
            principal.FindFirstValue(names.SecurityStampClaimType) is not { Length: > 0 } stamp ||
            ticket.Properties?.ExpiresUtc is not { } expiresAt)
            return null;
        return new(userId, sessionId, stamp, expiresAt);
    }
}

internal sealed class AdminMfaProofSource(StudyDbContext db, MfaSessionContext session, TimeProvider clock) : IGovernanceProofSource
{
    public async Task<GovernanceSessionProof?> ReadCurrentAsync(CancellationToken ct)
    {
        var current = await session.ReadAsync();
        if (current is null || current.ExpiresAt <= clock.GetUtcNow())
            return null;
        var row = await db.Set<AdminMfaSession>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.SessionId == current.SessionId && x.UserId == current.UserId, ct);
        if (row is null || row.RevokedAt is not null || row.SecurityStamp != current.Stamp ||
            row.ProofIssuedAt is not { } issued || row.ProofExpiresAt is not { } expires || expires > current.ExpiresAt ||
            expires <= clock.GetUtcNow())
            return null;
        return new(current.UserId, current.SessionId, row.SecurityStamp, row.AuthorizationEpoch, issued, expires, row.StepUpAt);
    }
}
