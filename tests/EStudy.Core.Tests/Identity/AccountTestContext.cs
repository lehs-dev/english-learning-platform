using EStudy.Application.Identity;
using EStudy.Application.Identity.Accounts.Authentication;
using EStudy.Application.Identity.Accounts.Profiles;
using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class AccountTestContext
{
    internal InMemoryAccounts Store { get; } = new();
    internal TestIdentity Identity { get; }
    internal AccountAuthenticationService Authentication { get; }
    internal AccountProfileService Profiles { get; }
    internal AccountProvisioningService Provisioning { get; }
    private readonly DateTimeOffset now;

    internal AccountTestContext(Actor administrator, DateTimeOffset now)
    {
        this.now = now;
        Identity = new(administrator);
        var clock = new TestClock(now);
        Authentication = new(Store, Store, Store, Store, Store, clock);
        Profiles = new(Store, Store, Identity, clock);
        Provisioning = new(Store, Store, Store, Store, Identity, clock);
        Store.Roles.Add(
            "Learner",
            new(Guid.NewGuid(), false, 0, new HashSet<string>(), false)
        );
        Store.Roles.Add(
            PortalRoles.CourseCreator,
            new(Guid.NewGuid(), false, 0, new HashSet<string>(), false)
        );
        Store.Roles.Add(
            PortalRoles.Administrator,
            new(
                Guid.NewGuid(),
                false,
                2,
                new HashSet<string>
                {
                    Permissions.AdminAccess,
                    Permissions.AssignRoles,
                },
                false
            )
        );
    }

    internal Guid AddAccount(string kind)
    {
        var id = Guid.NewGuid();
        var email = $"account-{id:N}@example.com";
        Store.Identities.Add(
            id,
            new(id, kind == "Teacher" ? $"t_{id:N}" : email, email, true, true)
        );
        Store.States.Add(id, new(id, kind, "Active", false, Guid.NewGuid()));
        Store.Profiles.Add(
            id,
            new(id, email, "Existing Name", kind, "Active", false, now)
        );
        Store.Lockouts.Add(id, new(null, 0));
        return id;
    }
}
