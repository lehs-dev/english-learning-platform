using EStudy.Application.Common;
using EStudy.Application.Identity.V2;
using EStudy.Domain.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.V2;

internal sealed class GoogleIdentity(
    PlatformDbContext db,
    UserManager<IdentityUser<Guid>> users,
    TimeProvider clock
) : IGoogleIdentity
{
    public async Task<Guid?> LinkedAsync(string subject) =>
        (await users.FindByLoginAsync("Google", subject))?.Id;

    public async Task<Guid?> AccountAsync(string email) =>
        (await users.FindByEmailAsync(email))?.Id;

    public Task StageAsync(string hash, GoogleProof p, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"""
DELETE app.GoogleTransactions WHERE ExpiresAt<=SYSUTCDATETIME();
INSERT app.GoogleTransactions(Digest,Subject,Email,Verified,Existing,ExpiresAt)
VALUES({hash},{p.Subject},{p.Email},{p.Verified},CONVERT(uniqueidentifier,{p.Existing}),DATEADD(minute,10,SYSUTCDATETIME()))
""",
            ct
        );

    public async Task<GoogleProof?> TakeAsync(
        string hash,
        CancellationToken ct
    ) =>
        (
            await db
                .Database.SqlQuery<GoogleProof>(
                    $"DELETE app.GoogleTransactions OUTPUT deleted.Subject,deleted.Email,deleted.Verified,deleted.Existing WHERE Digest={hash} AND ExpiresAt>SYSUTCDATETIME()"
                )
                .ToListAsync(ct)
        ).SingleOrDefault();

    public async Task AttachAsync(Guid id, string subject)
    {
        var user = await users.FindByIdAsync(id.ToString()) ?? throw Conflict();
        if (
            (await users.GetLoginsAsync(user)).Any(l =>
                l.LoginProvider == "Google"
            )
            || !(
                await users.AddLoginAsync(
                    user,
                    new UserLoginInfo("Google", subject, "Google")
                )
            ).Succeeded
        )
            throw Conflict();
    }

    public async Task<Guid> CreateAsync(
        GoogleProof p,
        string handle,
        string name,
        CancellationToken ct
    )
    {
        var user = new IdentityUser<Guid>
        {
            Id = Guid.NewGuid(),
            UserName = p.Email,
            Email = p.Email,
            EmailConfirmed = p.Verified,
        };
        if (!(await users.CreateAsync(user)).Succeeded)
            throw Conflict();
        db.Add(
            AccountProfile.Register(
                user.Id,
                handle,
                name,
                clock.GetUtcNow().UtcDateTime
            )
        );
        await db.SaveChangesAsync(ct);
        return user.Id;
    }

    private static UseCaseException Conflict() =>
        new(409, "account.already_exists", "Account unavailable.");
}
