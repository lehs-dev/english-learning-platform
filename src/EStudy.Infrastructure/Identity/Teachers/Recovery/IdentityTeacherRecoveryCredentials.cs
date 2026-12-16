using EStudy.Application.Identity;
using EStudy.Application.Identity.Access;
using EStudy.Infrastructure.Identity.Access;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Teachers.Recovery;

internal sealed class IdentityTeacherRecoveryCredentials(
    StudyDbContext db,
    MfaSessionContext sessions,
    UserManager<IdentityUser<Guid>> users
) : ITeacherRecoveryCredentials
{
    private readonly LoadedIdentityUsers loadedUsers = new();

    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct) =>
        sessions.ReadAsync();

    public async Task<IdentityCredentialSnapshot?> LoadCurrentAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        loadedUsers.Remember(
            await db.Users.SingleOrDefaultAsync(user => user.Id == userId, ct)
        );

    public Task<bool> IsLockedOutAsync(Guid userId, CancellationToken ct) =>
        users.IsLockedOutAsync(loadedUsers.Require(userId));

    public Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    )
    {
        var user = loadedUsers.Require(userId);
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
    ) => (await users.AccessFailedAsync(loadedUsers.Require(userId))).Succeeded;

    public async Task<bool> EmailExistsAsync(
        string email,
        CancellationToken ct
    ) => await users.FindByEmailAsync(email) is not null;

    public Task<string> GenerateEmailChangeTokenAsync(
        Guid userId,
        string email,
        CancellationToken ct
    ) =>
        users.GenerateChangeEmailTokenAsync(loadedUsers.Require(userId), email);

    public async Task<bool> ChangeEmailAsync(
        Guid userId,
        string email,
        string token,
        CancellationToken ct
    ) =>
        (
            await users.ChangeEmailAsync(
                loadedUsers.Require(userId),
                email,
                token
            )
        ).Succeeded;
}
