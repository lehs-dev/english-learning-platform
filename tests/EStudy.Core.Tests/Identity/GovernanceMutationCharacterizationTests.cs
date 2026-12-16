using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Identity;

internal static class GovernanceMutationCharacterizationTests
{
    private static readonly Guid ActorId = Guid.Parse(
        "ba663a90-1985-45d9-aa18-4b716fc0ae46"
    );
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        10,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Governance mutation characterization",
            (
                "Role creation preserves runtime claims, governed provenance and save-check-commit order",
                CreateRole
            ),
            (
                "Role input rejects duplicate, unknown, protected and reserved grants",
                RoleValidation
            ),
            (
                "Role updates preserve retained provenance and advance only affected epochs",
                UpdateRole
            ),
            (
                "Own, archived and noneditable roles are protected before mutation",
                ProtectedRoles
            ),
            ("Roles with members cannot be archived", ArchiveRole),
            (
                "Membership changes enforce scope, epoch and desired state before writes",
                Membership
            ),
            (
                "Shared suspension stays in the caller transaction and locks the learner first",
                StagedSuspension
            ),
            (
                "The last eligible administrator check rolls back already saved mutations",
                LastAdministratorRollback
            ),
            (
                "Privileged suspension requires fresh verification and the expected revision",
                SuspensionAuthorization
            )
        );

    private static GovernanceMutationTestContext Create() => new(ActorId, Now);

    private static async Task CreateRole()
    {
        var context = Create();
        var result = await context.Service.CreateRoleAsync(
            "  Editors  ",
            [Permissions.ReadReports, Permissions.Create],
            default
        );
        Equal("Editors", context.Store.Roles[result.RoleId].Name);
        Equal("EDITORS", context.Store.Roles[result.RoleId].NormalizedName);
        Equal(
            Permissions.Create,
            context.Store.Claims[result.RoleId].Legacy.Single().Value
        );
        Equal(
            Permissions.ReadReports,
            context.Store.Claims[result.RoleId].Governed.Single()
        );
        Equal(
            (ActorId, Now),
            context.Store.GrantProvenance[
                (result.RoleId, Permissions.ReadReports)
            ]
        );
        Equal("roles.create", context.Store.Audits.Single().Action);
        Equal(
            "save,last-admin,commit",
            string.Join(',', context.Store.Events.TakeLast(3))
        );
        Equal(1, context.Store.Commits);
        Equal(true, context.Store.LastTransaction!.Disposed);
    }

    private static async Task RoleValidation()
    {
        var context = Create();
        await UseCaseErrorAsync(400, "identity.invalid_permissions", () =>
            context.Service.CreateRoleAsync(
                "Editors",
                [Permissions.Create, Permissions.Create],
                default
            )
        );
        await UseCaseErrorAsync(400, "identity.invalid_permissions", () =>
            context.Service.CreateRoleAsync(
                "Editors",
                [Permissions.Create.ToUpperInvariant()],
                default
            )
        );
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context.Service.CreateRoleAsync(
                "Editors",
                [Permissions.AdminAccess],
                default
            )
        );
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context.Service.CreateRoleAsync("learner", [], default)
        );
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context.Service.CreateRoleAsync(
                PortalRoles.PartnerTeacher,
                [],
                default
            )
        );
        await UseCaseErrorAsync(400, "identity.invalid_role_name", () =>
            context.Service.CreateRoleAsync(" ", [], default)
        );
        Equal(0, context.Store.Roles.Count);
        Equal(0, context.Store.Saves);
    }

    private static async Task UpdateRole()
    {
        var context = Create();
        var roleId = context.AddRole(
            Permissions.Create,
            Permissions.ReadReports
        );
        var memberId = context.AddAccount("Learner");
        context.Store.Memberships.Add((roleId, memberId));
        var provenance = context.Store.GrantProvenance[
            (roleId, Permissions.ReadReports)
        ];
        var first = await context.Service.UpdateRoleAsync(
            roleId,
            context.Store.Roles[roleId].Revision!,
            "Editors",
            [Permissions.ReadReports, Permissions.Create],
            default
        );
        Equal(2L, context.Store.Epochs[memberId]);
        Equal(0, context.Store.Events.Count(item => item == "advance"));
        Equal(
            provenance,
            context.Store.GrantProvenance[(roleId, Permissions.ReadReports)]
        );
        var second = await context.Service.UpdateRoleAsync(
            roleId,
            first.Revision,
            "Editors",
            [Permissions.ReadReports, Permissions.Review, Permissions.Create],
            default
        );
        Equal(false, first.Revision == second.Revision);
        Equal(3L, context.Store.Epochs[memberId]);
        Equal(
            provenance,
            context.Store.GrantProvenance[(roleId, Permissions.ReadReports)]
        );
        Equal(2, context.Store.Claims[roleId].Legacy.Count);
        Equal(1, context.Store.Audits.Last().Details["affectedUsers"]);
    }

    private static async Task ProtectedRoles()
    {
        var context = Create();
        var roleId = context.AddRole(Permissions.Create);
        var original = context.Store.Roles[roleId];
        context.Store.Memberships.Add((roleId, ActorId));
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context.Service.UpdateRoleAsync(
                roleId,
                original.Revision!,
                "Changed",
                [Permissions.Create],
                default
            )
        );
        context.Store.Memberships.Clear();
        context.Store.Claims[roleId] = new([new("unknown-claim", "value")], []);
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context.Service.UpdateRoleAsync(
                roleId,
                original.Revision!,
                "Changed",
                [Permissions.Create],
                default
            )
        );
        context.Store.Roles[roleId] = original with { IsArchived = true };
        await UseCaseErrorAsync(409, "identity.role_archived", () =>
            context.Service.ArchiveRoleAsync(
                roleId,
                original.Revision!,
                default
            )
        );
        Equal(0, context.Store.Commits);
        Equal(0, context.Store.Saves);
    }

    private static async Task ArchiveRole()
    {
        var context = Create();
        var roleId = context.AddRole(Permissions.Create);
        var revision = context.Store.Roles[roleId].Revision!;
        context.Store.Memberships.Add((roleId, Guid.NewGuid()));
        await UseCaseErrorAsync(409, "identity.role_has_members", () =>
            context.Service.ArchiveRoleAsync(roleId, revision, default)
        );
        Equal(false, context.Store.Roles[roleId].IsArchived);
        context.Store.Memberships.Clear();
        var archived = await context.Service.ArchiveRoleAsync(
            roleId,
            revision,
            default
        );
        Equal(true, archived.Archived);
        Equal(true, context.Store.Roles[roleId].IsArchived);
        Equal(false, revision == archived.Revision);
        Equal("roles.archive", context.Store.Audits.Single().Action);
    }

    private static async Task Membership()
    {
        var context = Create();
        var roleId = context.AddRole(Permissions.Create);
        var target = context.AddAccount("Learner");
        var roleRevision = context.Store.Roles[roleId].Revision!;
        context.Store.AuthorityAccount = context.Store.AuthorityAccount with
        {
            Scopes = new HashSet<UserManagementScope>(),
        };
        await UseCaseErrorAsync(
            404,
            "identity.governance_target_not_found",
            () =>
                context.Service.ChangeMembershipAsync(
                    target,
                    roleId,
                    roleRevision,
                    2,
                    true,
                    default
                )
        );
        context.Store.AuthorityAccount = context.Store.AuthorityAccount with
        {
            Scopes = new HashSet<UserManagementScope>
            {
                UserManagementScope.AllLearners,
            },
        };
        context.Store.Events.Clear();
        await UseCaseErrorAsync(409, "identity.stale_epoch", () =>
            context.Service.ChangeMembershipAsync(
                target,
                roleId,
                roleRevision,
                1,
                true,
                default
            )
        );
        Equal(false, context.Store.Events.Contains("membership"));
        var assigned = await context.Service.ChangeMembershipAsync(
            target,
            roleId,
            roleRevision,
            2,
            true,
            default
        );
        Equal(true, context.Store.Memberships.Contains((roleId, target)));
        Equal(3L, assigned.AuthorizationEpoch);
        await UseCaseErrorAsync(409, "identity.membership_conflict", () =>
            context.Service.ChangeMembershipAsync(
                target,
                roleId,
                assigned.RoleRevision,
                3,
                true,
                default
            )
        );
        context.Store.Accounts[target] = context.Store.Accounts[target] with
        {
            IsSuspended = true,
        };
        var revoked = await context.Service.ChangeMembershipAsync(
            target,
            roleId,
            assigned.RoleRevision,
            3,
            false,
            default
        );
        Equal(false, context.Store.Memberships.Contains((roleId, target)));
        Equal(4L, revoked.AuthorizationEpoch);
        Equal("roles.revoke", context.Store.Audits.Last().Action);
    }

    private static async Task StagedSuspension()
    {
        var context = Create();
        var target = context.AddAccount("Learner");
        var revision = context.Store.Accounts[target].Revision;
        context.Store.Proof = context.Store.Proof with
        {
            StepUpAt = Now.AddMinutes(-10),
        };
        await using var transaction = await context.Store.BeginAsync(default);
        var actor = await context.Authority.RequireAsync(
            Permissions.SuspendUsers,
            false,
            false,
            default
        );
        var result = await context.Suspensions.StageAsync(
            actor,
            target,
            revision,
            true,
            "Reviewed case",
            default
        );
        Equal(0, context.Store.Commits);
        Equal(0, context.Store.Saves);
        Equal(
            true,
            context.Store.Events.IndexOf("kind")
                < context.Store.Events.IndexOf("study-day")
        );
        Equal(
            true,
            context.Store.Events.IndexOf("study-day")
                < context.Store.Events.IndexOf("account")
        );
        Equal(true, context.Store.Accounts[target].IsSuspended);
        Equal(false, context.Store.SecurityStamps[target] == "prior-stamp");
        Equal(3L, result.AuthorizationEpoch);
        Equal(
            context.Store.SuspensionEvents.Single(),
            context.Store.Audits.Single().Details["eventId"]
        );
        await transaction.CommitAsync(default);
    }

    private static async Task LastAdministratorRollback()
    {
        var context = Create();
        var target = context.AddAccount("Admin");
        var original = context.Store.Accounts[target];
        context.Store.NoEligibleAdministrator = true;
        await UseCaseErrorAsync(409, "identity.last_super_admin", () =>
            context.Service.ChangeSuspensionAsync(
                target,
                original.Revision,
                true,
                "Reviewed case",
                default
            )
        );
        Equal(original, context.Store.Accounts[target]);
        Equal("prior-stamp", context.Store.SecurityStamps[target]);
        Equal(2L, context.Store.Epochs[target]);
        Equal(0, context.Store.Audits.Count);
        Equal(0, context.Store.Commits);
        Equal(
            "save,last-admin,rollback",
            string.Join(',', context.Store.Events.TakeLast(3))
        );
        Equal(true, context.Store.LastTransaction!.Disposed);
    }

    private static async Task SuspensionAuthorization()
    {
        var context = Create();
        var target = context.AddAccount("Admin");
        var original = context.Store.Accounts[target];
        context.Store.Proof = context.Store.Proof with
        {
            StepUpAt = Now.AddMinutes(-5),
        };
        await UseCaseErrorAsync(403, "identity.step_up_required", () =>
            context.Service.ChangeSuspensionAsync(
                target,
                original.Revision,
                true,
                "Reviewed case",
                default
            )
        );
        context.Store.Proof = context.Store.Proof with { StepUpAt = Now };
        await UseCaseErrorAsync(409, "identity.stale_revision", () =>
            context.Service.ChangeSuspensionAsync(
                target,
                Guid.NewGuid(),
                true,
                "Reviewed case",
                default
            )
        );
        Equal(original, context.Store.Accounts[target]);
        Equal(0, context.Store.Saves);
        Equal(0, context.Store.Commits);
    }
}
