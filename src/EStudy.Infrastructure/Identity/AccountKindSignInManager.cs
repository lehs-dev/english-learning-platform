using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

internal sealed class AccountKindSignInManager(
    UserManager<IdentityUser<Guid>> users,
    IHttpContextAccessor context,
    IUserClaimsPrincipalFactory<IdentityUser<Guid>> claims,
    IOptions<IdentityOptions> options,
    ILogger<SignInManager<IdentityUser<Guid>>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<IdentityUser<Guid>> confirmation,
    StudyDbContext db
)
    : SignInManager<IdentityUser<Guid>>(
        users,
        context,
        claims,
        options,
        logger,
        schemes,
        confirmation
    )
{
    public override async Task<bool> CanSignInAsync(IdentityUser<Guid> user)
    {
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == user.Id);
        if (state?.AccountKind != "Teacher")
            return await base.CanSignInAsync(user);
        return await TeacherCredentialEligibility.IsEligibleAsync(
            db,
            user,
            state,
            CancellationToken.None
        );
    }
}
