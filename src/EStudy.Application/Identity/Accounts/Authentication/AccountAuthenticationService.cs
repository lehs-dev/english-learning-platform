using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Application.Identity.Accounts.Registration;

namespace EStudy.Application.Identity.Accounts.Authentication;

public sealed class AccountAuthenticationService(
    IAccountCreationStore accounts,
    IAccountProvisioningQueries provisioning,
    IAccountSignInStore signIn,
    IAccountUnitOfWork unitOfWork,
    ITrialAccountProvider trialAccounts,
    TimeProvider clock
) : IAccountAuthentication
{
    public async Task RegisterAsync(
        RegisterAccountRequest input,
        CancellationToken ct
    )
    {
        var registration = AccountRegistrationPolicy.Validate(input);
        var id = Guid.NewGuid();
        var account = new AccountIdentityCreation(
            id,
            $"l_{id:N}",
            registration.Email,
            true,
            true
        );
        try
        {
            await using var transaction = await unitOfWork.BeginAsync(ct);
            AccountRegistrationPolicy.RequireLearnerRole(
                await provisioning.FindRoleAsync("Learner", ct)
            );
            switch (
                await accounts.CreateIdentityAsync(
                    account,
                    registration.Password,
                    ct
                )
            )
            {
                case AccountIdentityCreationResult.Created:
                    break;
                case AccountIdentityCreationResult.Duplicate:
                    return;
                case AccountIdentityCreationResult.InvalidPassword:
                    throw AccountErrors.InvalidPassword();
                case AccountIdentityCreationResult.InvalidEmail:
                    throw AccountErrors.InvalidEmail();
                default:
                    throw new InvalidOperationException(
                        "Academic registration failed unexpectedly."
                    );
            }
            if (!await accounts.AssignRoleAsync(id, "Learner", ct))
                throw new InvalidOperationException(
                    "Learner role assignment failed."
                );
            accounts.AddState(
                id,
                registration.Name,
                "Learner",
                clock.GetUtcNow()
            );
            accounts.AddLearnerProfile(id, registration.Name);
            unitOfWork.AddAudit(
                new(
                    id,
                    "academic.account.register",
                    id,
                    clock.GetUtcNow(),
                    Guid.NewGuid(),
                    new Dictionary<string, object?>
                    {
                        ["accountKind"] = "Learner",
                        ["activationState"] = "Active",
                    }
                )
            );
            await unitOfWork.AdvanceAuthorizationAsync(id, ct);
            await unitOfWork.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DuplicateAccountIdentityException)
        {
            unitOfWork.ResetAfterFailedWrite();
        }
    }

    public async Task LoginAsync(
        AccountCredentialsRequest input,
        CancellationToken ct
    )
    {
        var identifier = AccountSignInPolicy.Identifier(input);
        var teacherOnly = AccountSignInPolicy.IsTeacherUsername(
            identifier,
            input.Portal
        );
        var accountId = teacherOnly
            ? await signIn.FindByNameAsync(identifier, ct)
            : await signIn.FindByEmailAsync(identifier, ct);
        await SignInAsync(
            accountId,
            input.Password!,
            input.Portal == "admin",
            ct,
            rememberMe: input.RememberMe,
            teacherOnly: teacherOnly
        );
    }

    public async Task LoginTrialAsync(CancellationToken ct)
    {
        var trial = trialAccounts.Find() ?? throw AccountErrors.InvalidLogin();
        await SignInAsync(
            await signIn.FindByIdAsync(trial.AccountId, ct),
            trial.Password,
            false,
            ct,
            trial: true
        );
    }

    private async Task SignInAsync(
        Guid? accountId,
        string password,
        bool administrator,
        CancellationToken ct,
        bool trial = false,
        bool rememberMe = false,
        bool teacherOnly = false
    )
    {
        if (!accountId.HasValue)
            throw AccountErrors.InvalidLogin();
        AccountSignInPolicy.RequireAccess(
            await signIn.ReadAccessAsync(accountId.Value, ct),
            administrator,
            trial,
            teacherOnly
        );
        if (
            !await signIn.PasswordSignInAsync(
                accountId.Value,
                password,
                rememberMe,
                ct
            )
        )
            throw AccountErrors.InvalidLogin();
    }
}
