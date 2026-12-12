using EStudy.Application.Identity;
using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Teachers.Partnership;

internal sealed class IdentityTeacherPartnershipContext(
    StudyDbContext db,
    MfaSessionContext sessions,
    UserManager<IdentityUser<Guid>> users,
    SignInManager<IdentityUser<Guid>> signIn
) : ITeacherPartnershipIdentity
{
    private readonly Dictionary<Guid, IdentityUser<Guid>> loadedUsers = [];

    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct) =>
        sessions.ReadAsync();

    public async Task<TeacherCredentialSnapshot?> ReadCredentialsAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Remember(
            await db
                .Users.AsNoTracking()
                .SingleOrDefaultAsync(user => user.Id == userId, ct)
        );

    public async Task<TeacherCredentialSnapshot?> LoadCredentialsAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Remember(
            await db.Users.SingleOrDefaultAsync(user => user.Id == userId, ct)
        );

    public async Task<TeacherCredentialSnapshot?> LoadCredentialsByNameAsync(
        string userName,
        CancellationToken ct
    ) => Remember(await users.FindByNameAsync(userName));

    public async Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) => await CurrentIdentityGrants.ReadGovernanceAsync(db, userId, ct);

    public Task<bool> HasPasswordAsync(Guid userId, CancellationToken ct) =>
        db.Users.AnyAsync(
            user => user.Id == userId && user.PasswordHash != null,
            ct
        );

    public async Task<bool> IsLockedOutAsync(
        Guid userId,
        CancellationToken ct
    ) => await users.IsLockedOutAsync(RequireUser(userId));

    public Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    )
    {
        var user = RequireUser(userId);
        return Task.FromResult(
            users.PasswordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash!,
                password
            ) != PasswordVerificationResult.Failed
        );
    }

    public async Task<bool> RecordFailedPasswordAsync(
        Guid userId,
        CancellationToken ct
    ) => (await users.AccessFailedAsync(RequireUser(userId))).Succeeded;

    public async Task<bool> AddPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    ) =>
        (await users.AddPasswordAsync(RequireUser(userId), password)).Succeeded;

    public async Task<bool> PasswordSignInAsync(
        Guid userId,
        string password,
        CancellationToken ct
    ) =>
        (
            await signIn.PasswordSignInAsync(
                RequireUser(userId),
                password,
                isPersistent: false,
                lockoutOnFailure: true
            )
        ).Succeeded;

    private IdentityUser<Guid> RequireUser(Guid userId) =>
        loadedUsers.GetValueOrDefault(userId)
        ?? throw new InvalidOperationException(
            "The credential snapshot must be loaded before an identity operation."
        );

    private TeacherCredentialSnapshot? Remember(IdentityUser<Guid>? user)
    {
        if (user is null)
            return null;
        loadedUsers[user.Id] = user;
        return new(
            user.Id,
            user.UserName,
            user.EmailConfirmed,
            user.PasswordHash is not null,
            user.SecurityStamp
        );
    }
}
