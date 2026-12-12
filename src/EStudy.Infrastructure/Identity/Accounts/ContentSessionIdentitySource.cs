using System.Security.Claims;
using EStudy.Application.Content;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

internal sealed class ContentSessionIdentitySource(
    IHttpContextAccessor http,
    IOptions<IdentityOptions> identityOptions,
    StudyDbContext database
) : IContentSessionIdentity
{
    public ContentSessionIdentity? ReadCurrent()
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
        database
            .Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => user.SecurityStamp)
            .SingleOrDefaultAsync(ct);
}
