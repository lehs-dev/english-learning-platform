using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

// Teacher username accounts have no required email until independently
// verified recovery setup. Preserve framework validation for email accounts.
internal sealed class AccountKindUserValidator(
    IdentityErrorDescriber errors,
    StudyDbContext db
) : UserValidator<IdentityUser<Guid>>(errors)
{
    public override async Task<IdentityResult> ValidateAsync(
        UserManager<IdentityUser<Guid>> manager,
        IdentityUser<Guid> user
    )
    {
        var kind = await db
            .AccountStates.AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .Select(x => x.AccountKind)
            .SingleOrDefaultAsync();
        if (kind != "Teacher" || user.Email is not null)
            return await base.ValidateAsync(manager, user);
        var name = user.UserName;
        if (
            name is not { Length: 34 }
            || !name.StartsWith("t_", StringComparison.Ordinal)
            || !name.Skip(2)
                .All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f')
        )
            return IdentityResult.Failed(Describer.InvalidUserName(name ?? ""));
        var existing = await manager.FindByNameAsync(name);
        return existing is null || existing.Id == user.Id
            ? IdentityResult.Success
            : IdentityResult.Failed(Describer.DuplicateUserName(name));
    }
}
