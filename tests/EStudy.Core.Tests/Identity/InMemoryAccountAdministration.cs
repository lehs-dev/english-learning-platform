using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.Administration;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class InMemoryAccountAdministration(
    AccountAdministrationSnapshot account
) : IAccountAdministrationStore
{
    internal AccountAdministrationSnapshot Account { get; private set; } =
        account;
    internal AdministratorScopeSnapshot Scope { get; set; } =
        new(false, [PortalRoles.Administrator], new HashSet<string>());
    internal bool OtherActiveAdministrator { get; set; } = true;
    internal bool HasPartnership { get; set; }
    internal bool Granted { get; set; }
    internal bool FailSave { get; set; }
    internal int Reads { get; private set; }
    internal int SuspensionWrites { get; private set; }
    internal int RoleWrites { get; private set; }
    internal int Commits { get; private set; }
    internal string? CheckedRole { get; private set; }
    internal TestApplicationTransaction? LastTransaction { get; private set; }

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        var before = Account;
        var grantedBefore = Granted;
        LastTransaction = new(
            () => Commits++,
            () =>
            {
                Account = before;
                Granted = grantedBefore;
            }
        );
        return Task.FromResult<IApplicationTransaction>(LastTransaction);
    }

    public Task<AccountAdministrationSnapshot> GetAsync(
        Guid accountId,
        CancellationToken ct
    )
    {
        Reads++;
        return Task.FromResult(Account);
    }

    public Task<AdministratorScopeSnapshot> GetAdministratorScopeAsync(
        Guid accountId,
        CancellationToken ct
    ) => Task.FromResult(Scope);

    public Task<bool> HasOtherActiveAdministratorAsync(
        Guid accountId,
        DateTimeOffset now,
        CancellationToken ct
    ) => Task.FromResult(OtherActiveAdministrator);

    public Task<bool> HasTeacherPartnershipAsync(
        Guid accountId,
        CancellationToken ct
    ) => Task.FromResult(HasPartnership);

    public Task<bool> IsInRoleAsync(
        Guid accountId,
        string role,
        CancellationToken ct
    )
    {
        CheckedRole = role;
        return Task.FromResult(Granted);
    }

    public Task SaveSuspensionAsync(
        Guid actorId,
        Guid accountId,
        ChangeAccountSuspensionRequest request,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        SuspensionWrites++;
        Account = Account with
        {
            IsSuspended = request.Suspend,
            Revision = Guid.NewGuid(),
        };
        if (FailSave)
            throw new IOException("Injected account write failure.");
        return Task.CompletedTask;
    }

    public Task SaveAuthoringRoleAsync(
        Guid actorId,
        Guid accountId,
        string role,
        bool grantedBefore,
        bool grant,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        RoleWrites++;
        Granted = grant;
        if (FailSave)
            throw new IOException("Injected role write failure.");
        return Task.CompletedTask;
    }
}
