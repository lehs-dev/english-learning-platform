using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Registration;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Profiles;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Accounts.Registration;

internal sealed class IdentityAccountCreationStore(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users
) : IAccountCreationStore
{
    private readonly Dictionary<Guid, IdentityUser<Guid>> createdUsers = [];

    public async Task<AccountIdentityCreationResult> CreateIdentityAsync(
        AccountIdentityCreation account,
        string password,
        CancellationToken ct
    )
    {
        var user = new IdentityUser<Guid>
        {
            Id = account.Id,
            UserName = account.UserName,
            Email = account.Email,
            EmailConfirmed = account.EmailConfirmed,
            LockoutEnabled = account.LockoutEnabled,
        };
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, password);
        }
        catch (DbUpdateException error)
            when (IdentityWriteErrors.IsDuplicateIdentity(error))
        {
            throw new DuplicateAccountIdentityException(error);
        }
        if (result.Succeeded)
        {
            createdUsers[user.Id] = user;
            return AccountIdentityCreationResult.Created;
        }
        if (IdentityWriteErrors.IsDuplicateIdentity(result))
            return AccountIdentityCreationResult.Duplicate;
        if (
            result.Errors.Any(error =>
                error.Code.StartsWith("Password", StringComparison.Ordinal)
            )
        )
            return AccountIdentityCreationResult.InvalidPassword;
        if (
            result.Errors.Any(error =>
                error.Code is "InvalidEmail" or "InvalidUserName"
            )
        )
            return AccountIdentityCreationResult.InvalidEmail;
        return AccountIdentityCreationResult.Failed;
    }

    public async Task<bool> AssignRoleAsync(
        Guid accountId,
        string roleName,
        CancellationToken ct
    )
    {
        var user = createdUsers.GetValueOrDefault(accountId)
            ?? await users.FindByIdAsync(accountId.ToString())
            ?? throw new InvalidOperationException(
                "Created identity no longer exists."
            );
        try
        {
            return (await users.AddToRoleAsync(user, roleName)).Succeeded;
        }
        catch (DbUpdateException error)
            when (IdentityWriteErrors.IsDuplicateIdentity(error))
        {
            throw new DuplicateAccountIdentityException(error);
        }
    }

    public void AddState(
        Guid accountId,
        string displayName,
        string accountKind,
        DateTimeOffset now,
        string? handle = null
    ) =>
        db.AccountStates.Add(
            accountKind == "Learner"
                ? AccountState.NewLearner(accountId, displayName, now, handle)
                : AccountState.NewAcademicStaff(
                    accountId,
                    displayName,
                    accountKind,
                    now
                )
        );

    public void AddLearnerProfile(Guid accountId, string displayName) =>
        db.Set<LearnerStudyProfileRow>()
            .Add(
                LearnerStudyProfileStore.NewLearner(
                    accountId,
                    displayName,
                    false
                )
            );

    public void AddTeacherLink(
        Guid learnerId,
        Guid teacherId,
        DateTimeOffset now
    ) => db.Set<TeacherAccountLink>().Add(new(learnerId, teacherId, now));
}
