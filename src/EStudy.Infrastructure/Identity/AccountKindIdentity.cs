using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Identity;

// Teacher username accounts have no required email until independently
// verified recovery setup. Preserve framework validation for email accounts.
internal sealed class AccountKindUserValidator(IdentityErrorDescriber errors, StudyDbContext db)
    : UserValidator<IdentityUser<Guid>>(errors)
{
    public override async Task<IdentityResult> ValidateAsync(UserManager<IdentityUser<Guid>> manager, IdentityUser<Guid> user)
    {
        var kind = await db.AccountStates.AsNoTracking().Where(x => x.UserId == user.Id).Select(x => x.AccountKind).SingleOrDefaultAsync();
        if (kind != "Teacher" || user.Email is not null)
            return await base.ValidateAsync(manager, user);
        var name = user.UserName;
        if (name is not { Length: 34 } || !name.StartsWith("t_", StringComparison.Ordinal) ||
            !name.Skip(2).All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f'))
            return IdentityResult.Failed(errors.InvalidUserName(name ?? ""));
        var existing = await manager.FindByNameAsync(name);
        return existing is null || existing.Id == user.Id ? IdentityResult.Success : IdentityResult.Failed(errors.DuplicateUserName(name));
    }
}

internal sealed class AccountKindSignInManager(UserManager<IdentityUser<Guid>> users, IHttpContextAccessor context,
    IUserClaimsPrincipalFactory<IdentityUser<Guid>> claims, IOptions<IdentityOptions> options,
    ILogger<SignInManager<IdentityUser<Guid>>> logger, IAuthenticationSchemeProvider schemes,
    IUserConfirmation<IdentityUser<Guid>> confirmation, StudyDbContext db)
    : SignInManager<IdentityUser<Guid>>(users, context, claims, options, logger, schemes, confirmation)
{
    public override async Task<bool> CanSignInAsync(IdentityUser<Guid> user)
    {
        var state = await db.AccountStates.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id);
        if (state?.AccountKind != "Teacher")
            return await base.CanSignInAsync(user);
        return await TeacherCredentialEligibility.IsEligibleAsync(db, user, state, CancellationToken.None);
    }
}

internal static class TeacherCredentialEligibility
{
    internal static async Task<bool> IsEligibleAsync(StudyDbContext db, IdentityUser<Guid> user, AccountState state, CancellationToken ct) =>
        state.AccountKind == "Teacher" && state.ActivationState == "Active" && state.ActivatedAt.HasValue && !state.IsSuspended &&
        !string.IsNullOrWhiteSpace(user.PasswordHash) && !string.IsNullOrWhiteSpace(user.SecurityStamp) &&
        await db.Set<TeacherAccountLink>().AnyAsync(x => x.TeacherId == user.Id, ct) &&
        !(await CurrentIdentityGrants.ReadGovernanceAsync(db, user.Id, ct)).Contains(Permissions.AdminAccess);
}
