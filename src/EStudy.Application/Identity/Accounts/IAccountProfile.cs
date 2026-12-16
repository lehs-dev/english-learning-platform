using EStudy.Application.Identity.Accounts.Profiles;

namespace EStudy.Application.Identity.Accounts;

public interface IAccountProfile
{
    Task<AccountProfileResponse> AccountAsync(Guid id, CancellationToken ct);
    Task RenameAsync(
        Guid id,
        ChangeDisplayNameRequest input,
        CancellationToken ct
    );
}
