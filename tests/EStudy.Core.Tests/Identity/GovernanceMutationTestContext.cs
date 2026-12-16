using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class GovernanceMutationTestContext
{
    internal InMemoryGovernanceMutations Store { get; }
    internal AccountGovernanceAuthority Authority { get; }
    internal GovernedSuspensionService Suspensions { get; }
    internal AccountGovernanceMutationService Service { get; }
    private readonly DateTimeOffset now;

    internal GovernanceMutationTestContext(Guid actorId, DateTimeOffset now)
    {
        this.now = now;
        Store = new(actorId, now);
        var clock = new TestClock(now);
        Authority = new(Store, Store, clock);
        Suspensions = new(Store, Store, Authority, clock);
        Service = new(Store, Store, Store, Authority, Suspensions, clock);
    }

    internal Guid AddRole(params string[] permissions)
    {
        var id = Guid.NewGuid();
        Store.Roles.Add(
            id,
            new(
                id,
                $"Role {id:N}",
                $"ROLE {id:N}",
                Guid.NewGuid().ToString("D"),
                false
            )
        );
        Store.Claims.Add(
            id,
            new(
                permissions
                    .Where(Permissions.IsRuntimeSupported)
                    .Select(code => new GovernanceRoleClaim("permission", code))
                    .ToArray(),
                permissions
                    .Where(code => !Permissions.IsRuntimeSupported(code))
                    .ToArray()
            )
        );
        foreach (var permission in Store.Claims[id].Governed)
            Store.GrantProvenance.Add(
                (id, permission),
                (Guid.NewGuid(), now.AddDays(-2))
            );
        return id;
    }

    internal Guid AddAccount(string kind)
    {
        var id = Guid.NewGuid();
        Store.Accounts.Add(id, new(id, kind, "Active", false, Guid.NewGuid()));
        Store.Epochs.Add(id, 2);
        Store.SecurityStamps.Add(id, "prior-stamp");
        return id;
    }
}
