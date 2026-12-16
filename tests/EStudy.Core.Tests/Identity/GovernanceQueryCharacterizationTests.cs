using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Application.Identity.AccountAdministration.Queries;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal static class GovernanceQueryCharacterizationTests
{
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        12,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Governance query characterization",
            (
                "Governance pages reject invalid and overflowing numbers before locking",
                PageValidationAsync
            ),
            (
                "Role reads retain offset, continuation and actor-scoped membership inputs",
                RolePaginationAsync
            ),
            (
                "Role permissions are deduplicated and ordered while malformed claims prevent editing",
                RoleProjectionAsync
            ),
            (
                "Role editing preserves reserved names, own membership and delegation ceilings",
                RoleEditabilityAsync
            ),
            (
                "Grantable permissions require structural authority and current exact grants",
                GrantableAsync
            ),
            (
                "Account readers require suspension authority or structural role assignment",
                AccountReaderAsync
            ),
            (
                "Account scope derives administrative and learner access before querying",
                AccountScopeAsync
            ),
            (
                "Audit reads use their distinct permission and return only the scoped result",
                AuditScopeAsync
            ),
            (
                "Missing targets and failed queries dispose read transactions without commit",
                FailedReadAsync
            ),
            (
                "Governance reads preserve their non-step-up authorization requirement",
                ReadWithoutStepUpAsync
            )
        );

    private static InMemoryGovernanceRead Fixture() => new(Guid.NewGuid(), Now);

    private static GovernanceRoleReadItem Role() =>
        new(
            new(Guid.NewGuid(), "Author", "AUTHOR", "revision", false),
            new([new("permission", Permissions.Create)], []),
            false
        );

    private static async Task PageValidationAsync()
    {
        var fixture = Fixture();
        foreach (var page in new[] { 0, -1, int.MaxValue / 30 + 1 })
        {
            await TestAssert.UseCaseErrorAsync(
                400,
                "identity.invalid_page",
                () => fixture.Service.RolesAsync(page, default)
            );
            await TestAssert.UseCaseErrorAsync(
                400,
                "identity.invalid_page",
                () => fixture.Service.AccountsAsync(page, default)
            );
            await TestAssert.UseCaseErrorAsync(
                400,
                "identity.invalid_page",
                () => fixture.Service.AuditAsync(page, default)
            );
        }
        TestAssert.Equal(0, fixture.Authority.Events.Count);
        TestAssert.Equal(0, fixture.Reads);
    }

    private static async Task RolePaginationAsync()
    {
        var fixture = Fixture();
        fixture.Roles.Add(Role());
        fixture.HasMore = true;
        var result = await fixture.Service.RolesAsync(3, default);
        TestAssert.Equal(60, fixture.LastOffset);
        TestAssert.Equal(30, fixture.LastSize);
        TestAssert.Equal<Guid?>(
            fixture.Authority.AuthorityAccount.UserId,
            fixture.LastActor
        );
        TestAssert.Equal(3, result.Roles.Page);
        TestAssert.Equal(true, result.Roles.HasMore);
        TestAssert.Equal(true, result.Roles.Items.Single().Editable);
        TestAssert.Equal(1, fixture.Authority.Commits);
        TestAssert.Equal(0, fixture.Authority.Saves);
    }

    private static Task RoleProjectionAsync() =>
        TestAssert.Sync(() =>
        {
            var fixture = Fixture();
            var item = Role() with
            {
                Role = new(Guid.NewGuid(), null, "AUTHOR", null, false),
                Claims = new(
                    [
                        new("permission", Permissions.Review),
                        new("permission", Permissions.Create),
                        new("permission", Permissions.Create),
                        new("permission", "unsupported"),
                        new("other", Permissions.Publish),
                    ],
                    [Permissions.ReadReports, Permissions.Review]
                ),
            };
            var view = AccountGovernanceReadPolicy.RoleView(
                fixture.Actor(),
                item
            );
            TestAssert.Equal(
                "content.create|content.review|reports.read",
                string.Join('|', view.Permissions)
            );
            TestAssert.Equal("", view.Name);
            TestAssert.Equal("", view.Revision);
            TestAssert.Equal(false, view.Editable);
        });

    private static Task RoleEditabilityAsync() =>
        TestAssert.Sync(() =>
        {
            var fixture = Fixture();
            var valid = Role();
            TestAssert.Equal(
                true,
                AccountGovernanceReadPolicy
                    .RoleView(fixture.Actor(), valid)
                    .Editable
            );
            foreach (
                var invalid in new[]
                {
                    valid with
                    {
                        AssignedToActor = true,
                    },
                    valid with
                    {
                        Role = valid.Role with { IsArchived = true },
                    },
                    valid with
                    {
                        Role = valid.Role with { NormalizedName = "LEARNER" },
                    },
                    valid with
                    {
                        Role = valid.Role with
                        {
                            NormalizedName = "TEACHERAUTHORING",
                        },
                    },
                    valid with
                    {
                        Claims = new(
                            valid.Claims.Legacy,
                            [Permissions.ManageOwnTeacherProfile]
                        ),
                    },
                    valid with
                    {
                        Claims = new(
                            [new("permission", Permissions.Publish)],
                            []
                        ),
                    },
                }
            )
                TestAssert.Equal(
                    false,
                    AccountGovernanceReadPolicy
                        .RoleView(fixture.Actor(), invalid)
                        .Editable
                );
            TestAssert.Equal(
                false,
                AccountGovernanceReadPolicy
                    .RoleView(fixture.Actor(structural: false), valid)
                    .Editable
            );
        });

    private static Task GrantableAsync() =>
        TestAssert.Sync(() =>
        {
            var fixture = Fixture();
            fixture.Authority.ActorGrants.Add(
                Permissions.ManageOwnTeacherProfile
            );
            fixture.Authority.ActorGrants.Add("CONTENT.PUBLISH");
            var result = AccountGovernanceReadPolicy.Grantable(fixture.Actor());
            TestAssert.Equal(
                true,
                new HashSet<string>
                {
                    Permissions.Create,
                    Permissions.Review,
                    Permissions.ReadReports,
                }.SetEquals(result)
            );
            TestAssert.Equal(
                0,
                AccountGovernanceReadPolicy
                    .Grantable(fixture.Actor(structural: false))
                    .Length
            );
        });

    private static async Task AccountReaderAsync()
    {
        var fixture = Fixture();
        fixture.Authority.ActorGrants.Remove(Permissions.SuspendUsers);
        fixture.Authority.ActorGrants.Remove(Permissions.ReinstateUsers);
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.governance_forbidden",
            () => fixture.Service.AccountsAsync(1, default)
        );
        TestAssert.Equal(0, fixture.Reads);
        TestAssert.Equal(false, fixture.Authority.LastTransaction!.Committed);
        fixture.Authority.ActorGrants.Add(Permissions.ReinstateUsers);
        await fixture.Service.AccountsAsync(1, default);
        TestAssert.Equal(1, fixture.Reads);
    }

    private static async Task AccountScopeAsync()
    {
        var fixture = Fixture();
        fixture.Authority.ActorGrants.Remove(Permissions.ConfigureSystem);
        fixture.Authority.AuthorityAccount = fixture
            .Authority
            .AuthorityAccount with
        {
            Scopes = new HashSet<UserManagementScope>
            {
                UserManagementScope.AllLearners,
            },
        };
        fixture.Account = new(
            Guid.NewGuid(),
            "Learner",
            "Active",
            false,
            Guid.NewGuid(),
            7,
            [Guid.NewGuid()]
        );
        var result = await fixture.Service.AccountAsync(
            fixture.Account.Id,
            default
        );
        TestAssert.Equal(
            new AccountGovernanceReadScope(false, true, false),
            fixture.LastScope
        );
        TestAssert.Equal(fixture.Account, result);
        fixture.Authority.ActorGrants.Add(Permissions.ConfigureSystem);
        fixture.Authority.AuthorityAccount = fixture
            .Authority
            .AuthorityAccount with
        {
            Scopes = new HashSet<UserManagementScope>(),
        };
        await fixture.Service.AccountsAsync(2, default);
        TestAssert.Equal(
            new AccountGovernanceReadScope(true, false, false),
            fixture.LastScope
        );
        TestAssert.Equal(30, fixture.LastOffset);
    }

    private static async Task AuditScopeAsync()
    {
        var fixture = Fixture();
        fixture.Authority.ActorGrants.Clear();
        fixture.Authority.ActorGrants.UnionWith([
            Permissions.AdminAccess,
            Permissions.ReadAudit,
        ]);
        fixture.Authority.AuthorityAccount = fixture
            .Authority
            .AuthorityAccount with
        {
            Scopes = new HashSet<UserManagementScope>
            {
                UserManagementScope.AllTeachers,
            },
        };
        var entry = new GovernanceAuditView(
            Guid.NewGuid(),
            "action",
            "Account",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now,
            "Success"
        );
        fixture.Audit.Add(entry);
        var page = await fixture.Service.AuditAsync(1, default);
        TestAssert.Equal(entry, page.Items.Single());
        TestAssert.Equal(
            new AccountGovernanceReadScope(false, false, true),
            fixture.LastScope
        );
        TestAssert.Equal(1, fixture.Authority.Commits);
    }

    private static async Task FailedReadAsync()
    {
        var fixture = Fixture();
        await TestAssert.UseCaseErrorAsync(
            404,
            "identity.governance_target_not_found",
            () => fixture.Service.AccountAsync(Guid.NewGuid(), default)
        );
        TestAssert.Equal(0, fixture.Authority.Commits);
        TestAssert.Equal(true, fixture.Authority.LastTransaction!.Disposed);
        fixture.FailRead = true;
        await TestAssert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.RolesAsync(1, default)
        );
        TestAssert.Equal(0, fixture.Authority.Commits);
        TestAssert.Equal(true, fixture.Authority.LastTransaction!.Disposed);
    }

    private static async Task ReadWithoutStepUpAsync()
    {
        var fixture = Fixture();
        fixture.Authority.Proof = fixture.Authority.Proof with
        {
            StepUpAt = null,
        };
        await fixture.Service.RolesAsync(1, default);
        await fixture.Service.AccountsAsync(1, default);
        await fixture.Service.AuditAsync(1, default);
        TestAssert.Equal(3, fixture.Authority.Commits);
    }
}
