using EStudy.Application.Identity.Accounts.Registration;
using EStudy.Application.SelfStudy;

namespace EStudy.Application.Identity.Accounts.Provisioning;

public sealed class AccountProvisioningService(
    IAccountCreationStore accounts,
    IAccountProvisioningQueries provisioning,
    IAccountLockoutStore lockouts,
    IAccountUnitOfWork unitOfWork,
    IIdentityAccess identity,
    TimeProvider clock
) : IAccountAdministration
{
    public async Task<CreatedAccountResponse> AdminCreateAsync(
        Guid currentId,
        CreateAdminAccountRequest input,
        CancellationToken ct
    )
    {
        var registration = AccountRegistrationPolicy.Validate(
            new(input.Name, input.Email, input.Password, input.ConfirmPassword)
        );
        var kind = input.Kind;
        var roleName = AccountProvisioningPolicy.RoleForKind(kind);
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await RequireAdministratorAsync(
            currentId,
            input.ExpectedAccountId,
            ct
        );
        var role = AccountProvisioningPolicy.RequireAvailableRole(
            await provisioning.FindRoleAsync(roleName, ct)
        );
        if (kind == "Learner")
            AccountRegistrationPolicy.RequireLearnerRole(role);
        if (kind == "Teacher")
        {
            if (!input.LinkedLearnerId.HasValue)
                throw AccountErrors.LearnerLinkUnavailable();
            AccountProvisioningPolicy.RequireTeacherLink(
                await provisioning.ReadTeacherLearnerLinkAsync(
                    input.LinkedLearnerId.Value,
                    ct
                )
            );
        }
        if (kind == "Admin")
            AccountProvisioningPolicy.RequireGrantableAdministratorRole(
                actor,
                role
            );

        var id = Guid.NewGuid();
        var userName =
            kind == "Teacher" ? "t_" + id.ToString("N") : registration.Email;
        try
        {
            var result = await accounts.CreateIdentityAsync(
                new(id, userName, registration.Email, true, true),
                registration.Password,
                ct
            );
            switch (result)
            {
                case AccountIdentityCreationResult.Created:
                    break;
                case AccountIdentityCreationResult.Duplicate:
                    throw AccountErrors.Duplicate();
                case AccountIdentityCreationResult.InvalidPassword:
                    throw AccountErrors.InvalidPassword();
                default:
                    throw new InvalidOperationException(
                        "Academic account could not be created."
                    );
            }
            if (!await accounts.AssignRoleAsync(id, roleName, ct))
                throw new InvalidOperationException(
                    "Academic account could not be assigned its role."
                );
            var now = clock.GetUtcNow();
            accounts.AddState(id, registration.Name, kind!, now);
            if (kind == "Learner")
                accounts.AddLearnerProfile(id, registration.Name);
            if (kind == "Teacher")
                accounts.AddTeacherLink(input.LinkedLearnerId!.Value, id, now);
            await unitOfWork.AdvanceAuthorizationAsync(id, ct);
            unitOfWork.AddAudit(
                new(
                    actor.Id,
                    "academic.account.create",
                    id,
                    now,
                    Guid.NewGuid(),
                    new Dictionary<string, object?>
                    {
                        ["accountKind"] = kind,
                        ["role"] = roleName,
                        ["status"] = "Active",
                    }
                )
            );
            await unitOfWork.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DuplicateAccountIdentityException)
        {
            throw AccountErrors.Duplicate();
        }
        return new(id, kind!);
    }

    public async Task UnlockAsync(
        Guid currentId,
        Guid id,
        UnlockAccountRequest input,
        CancellationToken ct
    )
    {
        var reason = AccountProvisioningPolicy.UnlockReason(input.Reason);
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await RequireAdministratorAsync(
            currentId,
            input.ExpectedAccountId,
            ct
        );
        var state = await lockouts.FindStateAsync(id, ct)
            ?? throw SelfStudyErrors.Missing();
        AccountProvisioningPolicy.RequireUnlockable(state, input.Revision);
        var lockout = await lockouts.FindLockoutAsync(id, ct)
            ?? throw SelfStudyErrors.Missing();
        var now = clock.GetUtcNow();
        var wasLocked = lockout.LockoutEnd > now;
        if (!wasLocked && lockout.FailedAttempts == 0)
            return;
        if (
            !await lockouts.ResetFailedAttemptsAsync(id, ct)
            || !await lockouts.ClearLockoutAsync(id, ct)
        )
            throw AccountErrors.Changed();
        var revision = await lockouts.RecordChangeAsync(id, now, ct);
        unitOfWork.AddAudit(
            new(
                actor.Id,
                "academic.account.unlock",
                id,
                now,
                revision,
                new Dictionary<string, object?>
                {
                    ["reason"] = reason,
                    ["lockedBefore"] = wasLocked,
                    ["lockedAfter"] = false,
                    ["failedAttemptsBefore"] = lockout.FailedAttempts,
                    ["failedAttemptsAfter"] = 0,
                }
            )
        );
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<Actor> RequireAdministratorAsync(
        Guid currentId,
        Guid expectedId,
        CancellationToken ct
    )
    {
        AccountProvisioningPolicy.RequireExpectedActor(currentId, expectedId);
        return AccountProvisioningPolicy.RequireAdministrator(
            await identity.GetActorAsync(currentId, ct)
        );
    }
}
