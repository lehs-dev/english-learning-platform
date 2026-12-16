using EStudy.Application.Common;

namespace EStudy.Application.Identity.Administration;

public interface IAccountAdministrationStore
{
    Task<IApplicationTransaction> BeginAsync(
        CancellationToken cancellationToken
    );
    Task<AccountAdministrationSnapshot> GetAsync(
        Guid accountId,
        CancellationToken cancellationToken
    );
    Task<AdministratorScopeSnapshot> GetAdministratorScopeAsync(
        Guid accountId,
        CancellationToken cancellationToken
    );
    Task<bool> HasOtherActiveAdministratorAsync(
        Guid accountId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );
    Task<bool> HasTeacherPartnershipAsync(
        Guid accountId,
        CancellationToken cancellationToken
    );
    Task<bool> IsInRoleAsync(
        Guid accountId,
        string role,
        CancellationToken cancellationToken
    );
    Task SaveSuspensionAsync(
        Guid actorId,
        Guid accountId,
        ChangeAccountSuspensionRequest request,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );
    Task SaveAuthoringRoleAsync(
        Guid actorId,
        Guid accountId,
        string role,
        bool grantedBefore,
        bool grant,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );
}
