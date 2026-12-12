using System.Security.Claims;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

// Preserve the existing private Development content workflow only. This is
// not MFA proof or production authority; the production guard remains closed.
internal sealed class LegacyContentMutationBoundary(
    StudyDbContext db,
    IHttpContextAccessor http,
    IIdentityAccess identity,
    IOptions<IdentityOptions> options,
    IHostEnvironment environment,
    GovernanceAuthority authority
) : IPrivilegedContentTransaction
{
    public async Task<T> ExecuteAsync<T>(
        Actor actor,
        string permission,
        Func<Actor, Task<T>> operation,
        CancellationToken ct
    )
    {
        if (!environment.IsDevelopment())
            throw new UseCaseException(
                403,
                "identity.privileged_mfa_required",
                "Privileged MFA is required."
            );
        var principal = http.HttpContext?.User;
        var claims = options.Value.ClaimsIdentity;
        if (
            principal?.Identity?.IsAuthenticated != true
            || !Guid.TryParse(
                principal.FindFirstValue(claims.UserIdClaimType),
                out var id
            )
            || id != actor.Id
        )
            throw InvalidSession();
        var stamp = principal.FindFirstValue(claims.SecurityStampClaimType);
        if (string.IsNullOrWhiteSpace(stamp))
            throw InvalidSession();

        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var currentStamp = await db
            .Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => u.SecurityStamp)
            .SingleOrDefaultAsync(ct);
        if (!string.Equals(currentStamp, stamp, StringComparison.Ordinal))
            throw InvalidSession();
        var current = await identity.GetActorAsync(id, ct)
            ?? throw InvalidSession();
        if (
            !current.Has(permission)
            || (
                permission != Permissions.Create
                && !current.Has(Permissions.AdminAccess)
            )
        )
            throw new UseCaseException(
                403,
                "access.denied",
                "Permission denied."
            );

        // Once the explicit controlled initial provisioning exists, all
        // privileged content mutations use real MFA authority, even in Development.
        // The uninitialized legacy fixture path is not a governed workspace.
        if (
            permission != Permissions.Create
            && await ControlledGovernanceBootstrap.IsInitializedAsync(db, ct)
        )
        {
            var required =
                permission == Permissions.Review
                    ? Permissions.ReturnContent
                    : permission;
            var governed = await authority.RequireAsync(
                required,
                false,
                false,
                ct
            );
            if (governed.UserId != actor.Id)
                throw InvalidSession();
        }
        var result = await operation(current);
        await tx.CommitAsync(ct);
        return result;
    }

    private static UseCaseException InvalidSession() =>
        new(401, "identity.invalid_session", "Sign in again.");
}
