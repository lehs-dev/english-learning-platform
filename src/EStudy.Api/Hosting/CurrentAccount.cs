using System.Security.Claims;
using EStudy.Application.Common;
using EStudy.Application.Identity;

internal sealed class CurrentAccount(
    IHttpContextAccessor accessor,
    IIdentityAccess identity
)
{
    // Re-read authority on demand. Privileged operations may acquire a lock between checks.
    internal Task<Actor?> FindAsync(CancellationToken ct)
    {
        var claim = accessor.HttpContext?.User.FindFirstValue(
            ClaimTypes.NameIdentifier
        );
        return Guid.TryParse(claim, out var id)
            ? identity.GetActorAsync(id, ct)
            : Task.FromResult<Actor?>(null);
    }

    internal async Task<Actor> RequireAsync(CancellationToken ct) =>
        await FindAsync(ct)
        ?? throw new UseCaseException(
            401,
            "identity.invalid_session",
            "Sign in again."
        );
}
