using EStudy.Application.Identity.Accounts.Provisioning;

namespace EStudy.Application.Identity.Accounts;

public interface IAccountAdministration
{
    Task<CreatedAccountResponse> AdminCreateAsync(
        Guid currentId,
        CreateAdminAccountRequest input,
        CancellationToken ct
    );
    Task UnlockAsync(
        Guid currentId,
        Guid id,
        UnlockAccountRequest input,
        CancellationToken ct
    );
}
