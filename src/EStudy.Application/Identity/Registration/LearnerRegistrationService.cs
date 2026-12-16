using EStudy.Application.Common;
using EStudy.Application.Identity.Access;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Application.Identity.Accounts.Registration;

namespace EStudy.Application.Identity;

public sealed class LearnerRegistrationService(
    IRegistrationCredentials credentials,
    IRegistrationAccounts registration,
    IAccountProvisioningQueries roles,
    IIdentityAccountFacts accounts,
    IAccountUnitOfWork unitOfWork,
    IIdentityTokenCodec tokens,
    TimeProvider clock
) : IRegistrationAccess
{
    public async Task<EmailConfirmation?> RegisterLearnerAsync(
        LearnerRegistration input,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var userId = Guid.NewGuid();
        try
        {
            await using var transaction = await unitOfWork.BeginAsync(ct);
            AccountRegistrationPolicy.RequireLearnerRole(
                await roles.FindRoleAsync("Learner", ct)
            );
            var result = await credentials.CreateAsync(
                userId,
                input.Email,
                input.Password,
                ct
            );
            if (result == AccountIdentityCreationResult.Duplicate)
                return null;
            if (result == AccountIdentityCreationResult.InvalidEmail)
                throw new UseCaseException(
                    400,
                    "identity.invalid_email",
                    "Provide a supported email address."
                );
            if (result == AccountIdentityCreationResult.InvalidPassword)
                throw new UseCaseException(
                    400,
                    "identity.invalid_password",
                    "Password does not meet the requirements."
                );
            if (result != AccountIdentityCreationResult.Created)
                throw new InvalidOperationException(
                    "Identity registration failed unexpectedly."
                );
            if (!await credentials.AssignLearnerRoleAsync(userId, ct))
                throw new InvalidOperationException(
                    "Learner role assignment failed."
                );
            registration.AddLearner(
                userId,
                input.DisplayName,
                clock.GetUtcNow()
            );
            await unitOfWork.AdvanceAuthorizationAsync(userId, ct);
            await unitOfWork.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DuplicateAccountIdentityException)
        {
            unitOfWork.ResetAfterFailedWrite();
            return null;
        }
        // Generating or delivering a confirmation does not extend the account write transaction.
        return await CreateConfirmationAsync(userId, input.Email, ct);
    }

    public async Task<EmailConfirmation?> GetConfirmationAsync(
        string email,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var user = await credentials.LoadByEmailAsync(email, ct);
        if (user is null || user.EmailConfirmed || user.Email is null)
            return null;
        if (
            !AccountEligibilityPolicy.AllowsLearnerConfirmation(
                await accounts.LoadStateAsync(user.Id, ct)
            )
        )
            return null;
        return await CreateConfirmationAsync(user.Id, user.Email, ct);
    }

    public async Task<bool> ConfirmEmailAsync(
        Guid userId,
        string token,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var decoded = tokens.Decode(token);
        if (decoded is null)
            return false;
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var user = await credentials.LoadByIdAsync(userId, ct);
        if (user is null || user.Email is null || user.EmailConfirmed)
            return false;
        if (
            !AccountEligibilityPolicy.AllowsLearnerConfirmation(
                await accounts.LoadStateAsync(user.Id, ct)
            )
        )
            return false;
        if (!await credentials.ConfirmEmailAsync(user.Id, decoded, ct))
            return false;
        await unitOfWork.AdvanceAuthorizationAsync(user.Id, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private async Task<EmailConfirmation> CreateConfirmationAsync(
        Guid userId,
        string email,
        CancellationToken ct
    ) =>
        new(
            userId,
            email,
            tokens.Encode(
                await credentials.GenerateConfirmationTokenAsync(userId, ct)
            )
        );
}
