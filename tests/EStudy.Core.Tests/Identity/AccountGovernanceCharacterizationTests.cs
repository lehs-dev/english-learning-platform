using EStudy.Application.Identity;
using EStudy.Application.Identity.Administration;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Identity;

internal static class AccountGovernanceCharacterizationTests
{
    private static readonly Actor Administrator = new(
        Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
        new HashSet<string>
        {
            Permissions.AdminAccess,
            Permissions.AssignRoles,
        },
        "Admin"
    );
    private static readonly Guid Target = Guid.Parse(
        "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"
    );
    private static readonly Guid Revision = Guid.Parse(
        "11111111-1111-1111-1111-111111111111"
    );
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Account-governance characterization",
            (
                "Suspension policy preserves validation precedence and error contracts",
                () => Sync(PolicyPrecedence)
            ),
            (
                "Administrators cannot suspend their own account",
                SelfManagementDenied
            ),
            (
                "The last active administrator cannot be suspended",
                LastAdministratorDenied
            ),
            (
                "Unchanged teacher permissions do not save or commit",
                NoOpTeacherRole
            ),
            (
                "Successful suspension writes once and commits",
                SuccessfulSuspension
            ),
            (
                "Account write failure rolls back and disposes without committing",
                FailedWrite
            ),
            (
                "Administrator permission is re-read before account mutation",
                RevokedPermission
            )
        );

    private static (
        AccountGovernanceService Service,
        InMemoryAccountAdministration Store,
        TestIdentity Identity
    ) Create(string kind = "Learner")
    {
        var store = new InMemoryAccountAdministration(
            new(Target, kind, "Active", false, Revision)
        );
        var identity = new TestIdentity(Administrator);
        return (new(store, identity, new TestClock(Now)), store, identity);
    }

    private static void PolicyPrecedence()
    {
        UseCaseError(403, "identity.self_management", () =>
            AccountSuspensionPolicy.Validate(
                Guid.Empty,
                Target,
                Revision,
                Guid.NewGuid(),
                false,
                false,
                ""
            )
        );
        UseCaseError(403, "identity.self_management", () =>
            AccountSuspensionPolicy.Validate(
                Target,
                Target,
                Revision,
                Guid.NewGuid(),
                false,
                false,
                ""
            )
        );
        UseCaseError(409, "identity.stale_revision", () =>
            AccountSuspensionPolicy.Validate(
                Administrator.Id,
                Target,
                Revision,
                Guid.NewGuid(),
                false,
                false,
                ""
            )
        );
        UseCaseError(400, "identity.reason_required", () =>
            AccountSuspensionPolicy.Validate(
                Administrator.Id,
                Target,
                Revision,
                Revision,
                false,
                false,
                "   "
            )
        );
        UseCaseError(400, "identity.reason_required", () =>
            AccountSuspensionPolicy.Validate(
                Administrator.Id,
                Target,
                Revision,
                Revision,
                false,
                true,
                new string('x', 1001)
            )
        );
        UseCaseError(409, "identity.account_state_conflict", () =>
            AccountSuspensionPolicy.Validate(
                Administrator.Id,
                Target,
                Revision,
                Revision,
                false,
                false,
                "Reason"
            )
        );
        AccountSuspensionPolicy.Validate(
            Administrator.Id,
            Target,
            Revision,
            Revision,
            false,
            true,
            new string('x', 1000)
        );
    }

    private static async Task SelfManagementDenied()
    {
        var (service, store, _) = Create();
        await UseCaseErrorAsync(403, "identity.self_management", () =>
            service.SuspendAsync(
                Administrator.Id,
                Administrator.Id,
                new(Revision, true, "Reason"),
                default
            )
        );
        Equal(0, store.Reads);
        Equal(0, store.SuspensionWrites);
        Equal(false, store.LastTransaction!.Committed);
        Equal(true, store.LastTransaction.Disposed);
    }

    private static async Task LastAdministratorDenied()
    {
        var (service, store, _) = Create("Admin");
        store.OtherActiveAdministrator = false;
        await UseCaseErrorAsync(409, "academic.last_admin", () =>
            service.SuspendAsync(
                Administrator.Id,
                Target,
                new(Guid.NewGuid(), true, ""),
                default
            )
        );
        Equal(0, store.SuspensionWrites);
        Equal(0, store.Commits);
        Equal(true, store.LastTransaction!.Disposed);
    }

    private static async Task NoOpTeacherRole()
    {
        var (service, store, _) = Create("Teacher");
        store.Granted = true;
        store.HasPartnership = true;
        await service.SetTeacherRoleAsync(
            Administrator.Id,
            Target,
            new(Revision, true),
            default
        );
        Equal(PortalRoles.PartnerTeacher, store.CheckedRole);
        Equal(0, store.RoleWrites);
        Equal(0, store.Commits);
        Equal(true, store.LastTransaction!.Disposed);
        Equal(false, store.LastTransaction.Committed);
    }

    private static async Task SuccessfulSuspension()
    {
        var (service, store, _) = Create();
        await service.SuspendAsync(
            Administrator.Id,
            Target,
            new(Revision, true, "Reason"),
            default
        );
        Equal(1, store.SuspensionWrites);
        Equal(1, store.Commits);
        Equal(true, store.Account.IsSuspended);
        Equal(true, store.LastTransaction!.Committed);
        Equal(true, store.LastTransaction.Disposed);
    }

    private static async Task FailedWrite()
    {
        var (service, store, _) = Create();
        store.FailSave = true;
        await ThrowsAsync<IOException>(() =>
            service.SuspendAsync(
                Administrator.Id,
                Target,
                new(Revision, true, "Reason"),
                default
            )
        );
        Equal(1, store.SuspensionWrites);
        Equal(false, store.Account.IsSuspended);
        Equal(Revision, store.Account.Revision);
        Equal(0, store.Commits);
        Equal(false, store.LastTransaction!.Committed);
        Equal(true, store.LastTransaction.Disposed);
    }

    private static async Task RevokedPermission()
    {
        var (service, store, identity) = Create();
        identity.Current = Administrator with
        {
            Permissions = new HashSet<string> { Permissions.AdminAccess },
        };
        await UseCaseErrorAsync(403, "academic.account_admin_forbidden", () =>
            service.SuspendAsync(
                Administrator.Id,
                Target,
                new(Revision, true, "Reason"),
                default
            )
        );
        Equal(0, store.Reads);
        Equal(0, store.SuspensionWrites);
        Equal(0, store.Commits);
    }
}
