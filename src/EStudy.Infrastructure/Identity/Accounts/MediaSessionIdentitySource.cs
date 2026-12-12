using System.Security.Claims;
using EStudy.Application.Media;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

internal sealed class MediaSessionIdentitySource(
    IHttpContextAccessor http,
    IOptions<IdentityOptions> identityOptions,
    StudyDbContext db
) : IMediaSessionIdentity
{
    public MediaSessionIdentity? ReadCurrent()
    {
        var principal = http.HttpContext?.User;
        var claims = identityOptions.Value.ClaimsIdentity;
        return
            principal?.Identity?.IsAuthenticated == true
            && Guid.TryParse(
                principal.FindFirstValue(claims.UserIdClaimType),
                out var userId
            )
            && principal.FindFirstValue(claims.SecurityStampClaimType)
                is { } stamp
            ? new(userId, stamp)
            : null;
    }

    public Task<string?> ReadSecurityStampAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        db
            .Users.AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => x.SecurityStamp)
            .SingleOrDefaultAsync(ct);
}
