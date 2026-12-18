using EStudy.Application.Common;
using EStudy.Application.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Profiles;

internal sealed class PlatformCredentials(
    PlatformDbContext db,
    UserManager<IdentityUser<Guid>> manager
) : IPlatformCredentials
{
    public async Task CreateAsync(
        Guid id,
        string email,
        string password,
        CancellationToken ct,
        bool bootstrapAdmin = false
    )
    {
        ct.ThrowIfCancellationRequested();
        if (
            string.IsNullOrWhiteSpace(email)
            || email.Length > 256
            || string.IsNullOrEmpty(password)
        )
            throw new UseCaseException(
                400,
                "account.invalid_credentials",
                "Supply an email and password."
            );
        var user = new IdentityUser<Guid>
        {
            Id = id,
            UserName = id.ToString("N"),
            Email = email.Trim(),
            EmailConfirmed = bootstrapAdmin,
        };
        try
        {
            var result = await manager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new UseCaseException(
                    400,
                    "account.registration_failed",
                    string.Join(" ", result.Errors.Select(e => e.Description))
                );
        }
        catch (DbUpdateException e)
            when (e.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw new UseCaseException(
                409,
                "account.duplicate",
                "This email is already registered."
            );
        }
    }

    public async Task<PlatformTicket?> AuthenticateAsync(
        string email,
        string password,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            return null;
        var user = await manager.FindByEmailAsync(email.Trim());
        if (user == null)
            return null;
        try
        {
            if (user.TwoFactorEnabled || await manager.IsLockedOutAsync(user))
                return null;
            if (!await manager.CheckPasswordAsync(user, password))
            {
                await manager.AccessFailedAsync(user);
                return null;
            }
            if (!(await manager.ResetAccessFailedCountAsync(user)).Succeeded)
                return null;
            return new PlatformTicket(
                user.Id,
                await manager.GetSecurityStampAsync(user)
            );
        }
        finally
        {
            db.Entry(user).State = EntityState.Detached;
        }
    }

    public async Task<bool> IsCurrentAsync(
        PlatformTicket ticket,
        CancellationToken ct
    )
    {
        var stamp = await db
            .Users.AsNoTracking()
            .Where(x => x.Id == ticket.UserId)
            .Select(x => x.SecurityStamp)
            .SingleOrDefaultAsync(ct);
        return !string.IsNullOrEmpty(stamp)
            && string.Equals(
                stamp,
                ticket.SecurityStamp,
                StringComparison.Ordinal
            );
    }
}
