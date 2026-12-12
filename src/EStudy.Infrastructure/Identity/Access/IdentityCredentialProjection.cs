using EStudy.Application.Identity.Access;
using Microsoft.AspNetCore.Identity;

namespace EStudy.Infrastructure.Identity.Access;

internal static class IdentityCredentialProjection
{
    internal static IdentityCredentialSnapshot From(IdentityUser<Guid> user) =>
        new(
            user.Id,
            user.Email,
            user.EmailConfirmed,
            !string.IsNullOrWhiteSpace(user.PasswordHash),
            user.SecurityStamp
        );

    internal static AccountEligibilityState? From(AccountState? state) =>
        state is null
            ? null
            : new(
                state.AccountKind,
                state.ActivationState,
                state.ActivatedAt,
                state.IsSuspended
            );
}
