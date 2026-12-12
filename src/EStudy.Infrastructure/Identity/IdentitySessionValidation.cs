using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity;

// Validate on every authenticated request, without refreshing the ticket or extending expiry.
public static class IdentitySessionValidation
{
    public static async Task ValidateAsync(
        CookieValidatePrincipalContext context
    )
    {
        var services = context.HttpContext.RequestServices;
        var signIn = services.GetRequiredService<
            SignInManager<IdentityUser<Guid>>
        >();
        var users = services.GetRequiredService<
            UserManager<IdentityUser<Guid>>
        >();
        var db = services.GetRequiredService<StudyDbContext>();
        var clock = services.GetRequiredService<TimeProvider>();
        var limit = context.Properties.IsPersistent
            ? TimeSpan.FromDays(30)
            : TimeSpan.FromHours(8);
        var user = await signIn.ValidateSecurityStampAsync(context.Principal);
        if (
            user is not null
            && !await users.IsLockedOutAsync(user)
            && context.Properties.IssuedUtc is { } issued
            && clock.GetUtcNow() < issued + limit
        )
        {
            var state = await db
                .AccountStates.AsNoTracking()
                .SingleOrDefaultAsync(
                    s => s.UserId == user.Id,
                    context.HttpContext.RequestAborted
                );
            if (state?.AccountKind == "Teacher")
            {
                if (
                    await TeacherCredentialEligibility.IsEligibleAsync(
                        db,
                        user,
                        state,
                        context.HttpContext.RequestAborted
                    )
                )
                    return;
            }
            else if (
                user.EmailConfirmed
                && (
                    state is null
                    || (!state.IsSuspended && state.ActivationState == "Active")
                )
            )
                return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(
            IdentityConstants.ApplicationScheme
        );
    }
}
