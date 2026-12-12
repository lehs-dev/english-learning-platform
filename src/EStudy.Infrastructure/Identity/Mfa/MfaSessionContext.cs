using System.Security.Claims;
using EStudy.Application.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

internal sealed class MfaSessionContext(
    IHttpContextAccessor http,
    IOptions<IdentityOptions> options
)
{
    internal async Task<MfaSessionIdentity?> ReadAsync()
    {
        var context = http.HttpContext;
        if (context is null)
            return null;
        // Read the authenticated application ticket, not arbitrary claims or headers.
        var ticket = await context.AuthenticateAsync(
            IdentityConstants.ApplicationScheme
        );
        var principal = ticket.Principal;
        var names = options.Value.ClaimsIdentity;
        if (
            !ticket.Succeeded
            || principal?.Identity?.IsAuthenticated != true
            || !Guid.TryParse(
                principal.FindFirstValue(names.UserIdClaimType),
                out var userId
            )
            || userId == Guid.Empty
            || !Guid.TryParse(
                principal.FindFirstValue(MfaSessionClaim.Type),
                out var sessionId
            )
            || sessionId == Guid.Empty
            || principal.FindFirstValue(names.SecurityStampClaimType)
                is not { Length: > 0 } stamp
            || ticket.Properties?.ExpiresUtc is not { } expiresAt
        )
            return null;
        return new(userId, sessionId, stamp, expiresAt);
    }
}
