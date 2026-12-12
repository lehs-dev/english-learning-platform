using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Content;

public sealed class PrivilegedContentTransactionService(
    IAuthorizationContext context,
    IContentSessionIdentity session,
    IIdentityAccess identity,
    AccountGovernanceAuthority authority
) : IPrivilegedContentTransaction
{
    public async Task<T> ExecuteAsync<T>(
        Actor actor,
        string permission,
        Func<Actor, Task<T>> operation,
        CancellationToken ct
    )
    {
        if (!context.IsDevelopment)
            throw new UseCaseException(
                403,
                "identity.privileged_mfa_required",
                "Privileged MFA is required."
            );

        var currentSession = session.ReadCurrent();
        if (
            currentSession is null
            || currentSession.UserId != actor.Id
            || string.IsNullOrWhiteSpace(currentSession.SecurityStamp)
        )
            throw InvalidSession();

        await using var transaction = await context.BeginAsync(ct);
        var currentStamp = await session.ReadSecurityStampAsync(
            currentSession.UserId,
            ct
        );
        if (
            !string.Equals(
                currentStamp,
                currentSession.SecurityStamp,
                StringComparison.Ordinal
            )
        )
            throw InvalidSession();
        var current = await identity.GetActorAsync(currentSession.UserId, ct)
            ?? throw InvalidSession();
        if (
            !current.Has(permission)
            || permission != Permissions.Create
                && !current.Has(Permissions.AdminAccess)
        )
            throw new UseCaseException(
                403,
                "access.denied",
                "Permission denied."
            );

        // Initial provisioning switches the local fixture path to persisted MFA authority.
        // Preserve the author-only creation path and the existing editorial permission mapping.
        if (
            permission != Permissions.Create
            && await context.IsGovernanceInitializedAsync(ct)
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
        await transaction.CommitAsync(ct);
        return result;
    }

    private static UseCaseException InvalidSession() =>
        new(401, "identity.invalid_session", "Sign in again.");
}
