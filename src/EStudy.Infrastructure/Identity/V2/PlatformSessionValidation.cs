using System.Security.Claims;
using EStudy.Application.Identity.V2;
using EStudy.Domain.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity.V2;

public static class PlatformSessionValidation
{
    public static async Task ValidateAsync(
        CookieValidatePrincipalContext context
    )
    {
        var services = context.HttpContext.RequestServices;
        var db = services.GetRequiredService<PlatformDbContext>();
        var stamp = context.Principal?.FindFirstValue(
            V2AuthenticationSchemes.SecurityStampClaim
        );
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (
            !Guid.TryParse(id, out var userId)
            || string.IsNullOrWhiteSpace(stamp)
            || !await (
                from user in db.Users.AsNoTracking()
                join profile in db.Set<AccountProfile>().AsNoTracking()
                    on user.Id equals profile.UserId
                where
                    user.Id == userId
                    && user.SecurityStamp == stamp
                    && profile.State == "Active"
                    && (
                        profile.AccountKind != "Teacher"
                        || db.Set<TeacherProfile>()
                            .Any(teacher =>
                                teacher.UserId == profile.UserId
                                && teacher.State == "Active"
                            )
                    )
                select user.Id
            ).AnyAsync(context.HttpContext.RequestAborted)
        )
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(
                V2AuthenticationSchemes.Platform
            );
        }
    }
}
