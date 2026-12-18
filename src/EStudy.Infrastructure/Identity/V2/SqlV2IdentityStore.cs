using System.Security.Claims;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.V2;
using EStudy.Domain.Identity.Profiles;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.V2;

internal sealed class SqlV2IdentityStore(
    PlatformDbContext db,
    UserManager<IdentityUser<Guid>> users,
    IHttpContextAccessor http,
    IIdentityTokenCodec tokenCodec,
    TimeProvider clock
) : IV2IdentityStore
{
    public async Task<V2RegistrationResult> RegisterAsync(
        string email,
        string password,
        string displayName,
        string handle,
        CancellationToken ct
    )
    {
        if (
            await users.FindByEmailAsync(email) is not null
            || await db.Set<AccountProfile>()
                .AnyAsync(p => p.Handle == handle, ct)
        )
            throw DuplicateAccount();

        var userId = Guid.NewGuid();
        var user = new IdentityUser<Guid>
        {
            Id = userId,
            UserName = email,
            Email = email,
            EmailConfirmed = false,
            LockoutEnabled = true,
        };
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            if (
                result.Errors.Any(error =>
                    error.Code is "DuplicateUserName" or "DuplicateEmail"
                )
            )
                throw DuplicateAccount();
            throw new UseCaseException(
                422,
                "validation.failed",
                "Registration details are invalid."
            );
        }

        db.Set<AccountProfile>()
            .Add(
                AccountProfile.Register(
                    userId,
                    handle,
                    displayName,
                    clock.GetUtcNow().UtcDateTime
                )
            );
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException error)
            when (error.GetBaseException()
                    is SqlException { Number: 2601 or 2627 }
            )
        {
            throw DuplicateHandle();
        }
        await tx.CommitAsync(ct);

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        return new(
            userId,
            new EmailConfirmation(
                userId,
                email,
                tokenCodec.Encode($"{userId:D}:{token}")
            )
        );
    }

    public async Task<PasswordResetLink?> RecoveryAsync(
        string email,
        CancellationToken ct
    )
    {
        var user = await users.FindByEmailAsync(email);
        if (
            user == null
            || user.Email == null
            || await users.IsLockedOutAsync(user)
        )
            return null;
        await db.Entry(user).ReloadAsync(ct);
        if (
            !user.EmailConfirmed
            && !await db.Set<AccountProfile>()
                .AnyAsync(
                    x =>
                        x.UserId == user.Id
                        && x.AccountKind == "Teacher"
                        && x.State == "Active",
                    ct
                )
        )
            return null;
        var token = await users.GeneratePasswordResetTokenAsync(user);
        return new(
            user.Id,
            user.Email,
            tokenCodec.Encode($"{user.Id:D}:{token}")
        );
    }

    public async Task<bool> ResetAsync(
        string token,
        string password,
        CancellationToken ct
    )
    {
        var decoded = tokenCodec.Decode(token)?.Split(':', 2);
        if (decoded?.Length != 2 || !Guid.TryParse(decoded[0], out var id))
            return false;
        var user = await users.FindByIdAsync(id.ToString());
        if (user == null)
            return false;
        if (!user.EmailConfirmed)
        {
            if (
                !await db.Set<AccountProfile>()
                    .AnyAsync(
                        x =>
                            x.UserId == user.Id
                            && x.AccountKind == "Teacher"
                            && x.State == "Active",
                        ct
                    )
            )
                return false;
            user.EmailConfirmed = true;
        }
        return (
            await users.ResetPasswordAsync(user, decoded[1], password)
        ).Succeeded;
    }

    public async Task<bool> ConfirmEmailAsync(
        string token,
        CancellationToken ct
    )
    {
        var decoded = tokenCodec.Decode(token);
        if (decoded is null)
            return false;
        var separator = decoded.IndexOf(':');
        if (
            separator <= 0
            || !Guid.TryParse(decoded[..separator], out var userId)
        )
            return false;
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || user.EmailConfirmed)
            return false;
        var result = await users.ConfirmEmailAsync(
            user,
            decoded[(separator + 1)..]
        );
        return result.Succeeded;
    }

    public async Task<EmailConfirmation?> ResendAsync(
        string email,
        CancellationToken ct
    )
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || user.EmailConfirmed || user.Email is null)
            return null;
        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        return new(
            user.Id,
            user.Email,
            tokenCodec.Encode($"{user.Id:D}:{token}")
        );
    }

    public async Task<V2IdentitySnapshot?> AuthenticateAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct
    )
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
            return null;

        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            return null;
        }
        if (await users.IsLockedOutAsync(user))
            return null;

        if (!user.EmailConfirmed)
            return await ReadAsync(user.Id, ct);

        if (!(await users.ResetAccessFailedCountAsync(user)).Succeeded)
            return null;
        return await ReadAsync(user.Id, ct);
    }

    public async Task SignInAsync(
        V2IdentitySnapshot snapshot,
        bool rememberMe,
        CancellationToken ct
    )
    {
        var context = http.HttpContext
            ?? throw new InvalidOperationException(
                "A platform HTTP context is required for sign-in."
            );
        var identity = new ClaimsIdentity(
            [
                new Claim("estudy.browser", Guid.NewGuid().ToString("D")),
                new Claim(
                    ClaimTypes.NameIdentifier,
                    snapshot.UserId.ToString("D")
                ),
                new Claim(
                    V2AuthenticationSchemes.SecurityStampClaim,
                    snapshot.SecurityStamp
                ),
            ],
            V2AuthenticationSchemes.Platform
        );
        if (
            context.Request.Path == "/api/v2/auth/login"
            && context.Request.Cookies["EStudy.Google"]
                is { Length: 64 } pending
        )
            identity.AddClaim(
                new Claim(
                    "estudy.google.proof",
                    GoogleIdentityService.Hash(pending)
                )
            );
        await context.SignInAsync(
            V2AuthenticationSchemes.Platform,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = rememberMe }
        );
    }

    public async Task<V2IdentitySnapshot?> ReadAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var user = await db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == userId, ct);
        var profile = await db.Set<AccountProfile>()
            .AsNoTracking()
            .SingleOrDefaultAsync(profile => profile.UserId == userId, ct);
        if (user is null || profile is null)
            return null;
        var learner = await db.Set<LearnerProfile>()
            .AsNoTracking()
            .AnyAsync(learner => learner.UserId == userId, ct);
        var permissions = await db
            .Database.SqlQuery<string>(
                $"SELECT PermissionCode AS [Value] FROM app.vRolePermissions WHERE UserId={userId}"
            )
            .ToHashSetAsync(ct);
        return new(
            user.Id,
            profile.Handle,
            profile.PublicCode,
            profile.DisplayName,
            profile.AvatarUrl,
            profile.AccountKind,
            profile.State,
            user.EmailConfirmed,
            learner,
            profile.Stamp,
            user.SecurityStamp ?? string.Empty,
            permissions
        );
    }

    public Task SignOutAsync(CancellationToken ct) =>
        http.HttpContext?.SignOutAsync(V2AuthenticationSchemes.Platform)
        ?? Task.CompletedTask;

    public Task<bool> IsCurrentAsync(
        Guid userId,
        string securityStamp,
        CancellationToken ct
    ) =>
        db
            .Users.AsNoTracking()
            .AnyAsync(
                user =>
                    user.Id == userId && user.SecurityStamp == securityStamp,
                ct
            );

    private static UseCaseException DuplicateAccount() =>
        new(409, "account.already_exists", "Account already exists.");

    private static UseCaseException DuplicateHandle() =>
        new(409, "auth.handle_taken", "Handle is already in use.");
}
