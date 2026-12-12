using EStudy.Application.Identity;
using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Identity;

namespace EStudy.Core.Tests.Identity;

internal static class TeacherPartnershipCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Teacher partnership",
            (
                "failed learner reauthentication commits its failure count before denial",
                FailedPasswordCommitsAsync
            ),
            (
                "a failed Identity failure-count write rolls back the activation attempt",
                FailedPasswordWriteRollsBackAsync
            ),
            (
                "activation replay requires both current passwords and writes no second receipt",
                ActivationReplayAsync
            ),
            (
                "activation replay rejects a changed request or replacement password",
                ActivationReplayMismatchAsync
            ),
            (
                "activation invitation boundaries and request uniqueness precede password writes",
                ActivationGrantEligibilityAsync
            ),
            (
                "activation rollback restores password, account, grant, epoch and audit together",
                ActivationRollbackAsync
            ),
            (
                "Identity password rejection does not consume an activation grant",
                PasswordRejectionAsync
            ),
            (
                "reissue flushes the revoked grant before inserting its replacement",
                ReissueFlushOrderAsync
            ),
            (
                "a second reissue save failure restores the prior grant and revision",
                ReissueRollbackAsync
            ),
            (
                "portal reissue replay matches actor and reason before current account state",
                PortalReissueReplayAsync
            ),
            (
                "decision replay preserves one teacher and rejects receipt mismatch",
                DecisionReplayAsync
            ),
            (
                "portal provisioning preserves a legacy approval and surrogate-safe display name",
                LegacyApprovalAsync
            ),
            (
                "governed approval requires scope and recent proof before acquiring applicant lock",
                GovernedDecisionAuthorityAsync
            ),
            (
                "portal decisions retain their distinct review-permission boundary",
                PortalDecisionAuthorityAsync
            ),
            (
                "failed provisioning rolls back the application, role template and new account",
                ProvisioningRollbackAsync
            ),
            (
                "teacher role templates reject mixed grants, dormant state and foreign members",
                RoleTemplateIntegrityAsync
            ),
            (
                "new role templates preserve runtime claim, governed grants and audit marker",
                NewRoleTemplateAsync
            ),
            (
                "teacher sign-in and workspace reject username, grant and stamp drift",
                TeacherAccessAsync
            )
        );

    private static async Task FailedPasswordCommitsAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        var input = fixture.ActivationInput() with
        {
            LearnerPassword = "WrongPassword1!",
        };
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.reauthentication_failed",
            () =>
                fixture.Activation.ActivateAsync(
                    input,
                    input.NewPassword!,
                    default
                )
        );
        TestAssert.Equal(1, fixture.Store.PasswordFailures[fixture.LearnerId]);
        TestAssert.Equal(1, fixture.Store.Commits);
        TestAssert.Equal(0, fixture.Store.Saves);
        TestAssert.Equal(true, fixture.Store.LastTransaction!.Disposed);
        TestAssert.Equal(
            "PendingActivation",
            fixture.Store.Accounts[fixture.TeacherId].ActivationState
        );
        TestAssert.Equal<DateTimeOffset?>(
            null,
            fixture.Store.Grants[fixture.GrantId].ConsumedAt
        );
        TestAssert.Equal(0, fixture.Store.Epochs.Count);
        TestAssert.Equal(0, fixture.Store.Audits.Count);
    }

    private static async Task FailedPasswordWriteRollsBackAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        fixture.Store.FailedPasswordWriteSucceeds = false;
        var input = fixture.ActivationInput() with
        {
            LearnerPassword = "WrongPassword1!",
        };
        await ConflictAsync(() =>
            fixture.Activation.ActivateAsync(input, input.NewPassword!, default)
        );
        AssertRolledBack(fixture);
        TestAssert.Equal(0, fixture.Store.PasswordFailures.Count);
    }

    private static async Task ActivationReplayAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        var input = fixture.ActivationInput();
        var first = await fixture.Activation.ActivateAsync(
            input,
            input.NewPassword!,
            default
        );
        var revision = fixture.Store.Accounts[fixture.TeacherId].Revision;
        fixture.Store.Events.Clear();
        var repeated = await fixture.Activation.ActivateAsync(
            input,
            input.NewPassword!,
            default
        );
        TestAssert.Equal(first, repeated);
        TestAssert.Equal(
            revision,
            fixture.Store.Accounts[fixture.TeacherId].Revision
        );
        TestAssert.Equal(
            $"verify:{fixture.LearnerId}|verify:{fixture.TeacherId}",
            string.Join(
                '|',
                fixture.Store.Events.Where(value =>
                    value.StartsWith("verify:", StringComparison.Ordinal)
                )
            )
        );
        TestAssert.Equal(1, fixture.Store.Saves);
        TestAssert.Equal(2, fixture.Store.Commits);
        TestAssert.Equal(1L, fixture.Store.Epochs[fixture.TeacherId]);
        TestAssert.Equal(1, fixture.Store.Audits.Count);
        TestAssert.Equal(1, fixture.Store.Notices.Count);
    }

    private static async Task ActivationReplayMismatchAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        var input = fixture.ActivationInput();
        await fixture.Activation.ActivateAsync(
            input,
            input.NewPassword!,
            default
        );
        await ConflictAsync(() =>
            fixture.Activation.ActivateAsync(
                input with
                {
                    RequestId = Guid.NewGuid(),
                },
                input.NewPassword!,
                default
            )
        );
        await ConflictAsync(() =>
            fixture.Activation.ActivateAsync(
                input,
                "ChangedPassword1!",
                default
            )
        );
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.reauthentication_failed",
            () =>
                fixture.Activation.ActivateAsync(
                    input with
                    {
                        LearnerPassword = "WrongPassword1!",
                    },
                    input.NewPassword!,
                    default
                )
        );
        TestAssert.Equal(1, fixture.Store.Saves);
        TestAssert.Equal(2, fixture.Store.Commits);
        TestAssert.Equal(1, fixture.Store.PasswordFailures[fixture.LearnerId]);
    }

    private static async Task ActivationGrantEligibilityAsync()
    {
        foreach (
            var condition in new[]
            {
                "future",
                "expired",
                "revoked",
                "duplicate-request",
            }
        )
        {
            var fixture = new TeacherPartnershipTestContext();
            var input = fixture.ActivationInput();
            var grant = fixture.Store.Grants[fixture.GrantId];
            if (condition == "future")
                fixture.Store.Grants[grant.Id] = grant with
                {
                    IssuedAt = TeacherPartnershipTestContext.Now.AddTicks(1),
                };
            if (condition == "expired")
                fixture.Store.Grants[grant.Id] = grant with
                {
                    ExpiresAt = TeacherPartnershipTestContext.Now,
                };
            if (condition == "revoked")
                fixture.Store.Grants[grant.Id] = grant with
                {
                    RevokedAt = TeacherPartnershipTestContext.Now,
                };
            if (condition == "duplicate-request")
            {
                var other = grant with
                {
                    Id = Guid.NewGuid(),
                    ConsumedAt = TeacherPartnershipTestContext.Now,
                    ConsumedRequestId = input.RequestId,
                };
                fixture.Store.Grants.Add(other.Id, other);
            }
            await ConflictAsync(() =>
                fixture.Activation.ActivateAsync(
                    input,
                    input.NewPassword!,
                    default
                )
            );
            AssertRolledBack(fixture);
            TestAssert.Equal(
                false,
                fixture.Store.Events.Contains("add-password")
            );
        }
        var boundary = TeacherActivationGrantSnapshot.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            TeacherPartnershipTestContext.Now,
            null
        );
        TestAssert.Equal(
            TeacherPartnershipTestContext.Now.AddHours(72),
            boundary.ExpiresAt
        );
        TestAssert.Equal(
            true,
            TeacherActivationPolicy.Available(boundary, boundary.IssuedAt)
        );
        TestAssert.Equal(
            false,
            TeacherActivationPolicy.Available(boundary, boundary.ExpiresAt)
        );
    }

    private static async Task ActivationRollbackAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        fixture.Store.FailOnSave = 1;
        var original = fixture.Store.Accounts[fixture.TeacherId];
        var grant = fixture.Store.Grants[fixture.GrantId];
        var input = fixture.ActivationInput();
        await ConflictAsync(() =>
            fixture.Activation.ActivateAsync(input, input.NewPassword!, default)
        );
        AssertRolledBack(fixture);
        TestAssert.Equal(original, fixture.Store.Accounts[fixture.TeacherId]);
        TestAssert.Equal(grant, fixture.Store.Grants[fixture.GrantId]);
        TestAssert.Equal(
            false,
            fixture.Store.Credentials[fixture.TeacherId].HasPassword
        );
        TestAssert.Equal(
            false,
            fixture.Store.Passwords.ContainsKey(fixture.TeacherId)
        );
        TestAssert.Equal(0, fixture.Store.Epochs.Count);
        TestAssert.Equal(0, fixture.Store.Audits.Count);
        TestAssert.Equal(0, fixture.Store.Notices.Count);
    }

    private static async Task PasswordRejectionAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        fixture.Store.AddPasswordSucceeds = false;
        var input = fixture.ActivationInput();
        await TestAssert.UseCaseErrorAsync(
            400,
            "identity.invalid_password",
            () =>
                fixture.Activation.ActivateAsync(
                    input,
                    input.NewPassword!,
                    default
                )
        );
        AssertRolledBack(fixture);
        TestAssert.Equal(false, fixture.Store.Events.Contains("consume"));
    }

    private static async Task ReissueFlushOrderAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        var input = fixture.ReissueInput();
        var oldGrant = fixture.Store.Grants[fixture.GrantId];
        var result = await fixture.Activation.ReissueAsync(
            fixture.TeacherId,
            input,
            default
        );
        TestAssert.Equal(input.RequestId, result.GrantId);
        TestAssert.Equal(
            TeacherPartnershipTestContext.Now.AddHours(72),
            result.ExpiresAt
        );
        TestAssert.Equal(
            "revoke|renew|save|add-grant|advance-epoch|save|commit",
            string.Join(
                '|',
                fixture.Store.Events.Where(value =>
                    value
                        is "revoke"
                            or "renew"
                            or "save"
                            or "add-grant"
                            or "advance-epoch"
                            or "commit"
                )
            )
        );
        TestAssert.Equal<DateTimeOffset?>(
            TeacherPartnershipTestContext.Now,
            fixture.Store.Grants[oldGrant.Id].RevokedAt
        );
        TestAssert.Equal(2, fixture.Store.Saves);
        TestAssert.Equal(1, fixture.Store.Commits);
        TestAssert.Equal<object?>(
            oldGrant.ExpiresAt,
            fixture.Store.Audits.Single().Details["previousExpiresAt"]
        );
    }

    private static async Task ReissueRollbackAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        fixture.Store.FailOnSave = 2;
        var input = fixture.ReissueInput();
        var account = fixture.Store.Accounts[fixture.TeacherId];
        var grant = fixture.Store.Grants[fixture.GrantId];
        await ConflictAsync(() =>
            fixture.Activation.ReissueAsync(fixture.TeacherId, input, default)
        );
        AssertRolledBack(fixture);
        TestAssert.Equal(account, fixture.Store.Accounts[fixture.TeacherId]);
        TestAssert.Equal(grant, fixture.Store.Grants[fixture.GrantId]);
        TestAssert.Equal(
            false,
            fixture.Store.Grants.ContainsKey(input.RequestId)
        );
        TestAssert.Equal(0, fixture.Store.Notices.Count);
        TestAssert.Equal(0, fixture.Store.Audits.Count);
    }

    private static async Task PortalReissueReplayAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        fixture.UseSession(fixture.AdministratorId);
        var input = fixture.ReissueInput();
        await fixture.Activation.ReissuePortalAsync(
            fixture.TeacherId,
            input,
            default
        );
        fixture.Store.Accounts[fixture.TeacherId] = fixture.Store.Accounts[
            fixture.TeacherId
        ] with
        {
            ActivationState = "Active",
            IsSuspended = true,
        };
        fixture.Store.Grants[input.RequestId] = fixture.Store.Grants[
            input.RequestId
        ] with
        {
            ExpiresAt = TeacherPartnershipTestContext.Now.AddDays(-1),
            RevokedAt = TeacherPartnershipTestContext.Now,
        };
        await fixture.Activation.ReissuePortalAsync(
            fixture.TeacherId,
            input with
            {
                ExpectedRevision = Guid.NewGuid(),
            },
            default
        );
        TestAssert.Equal(2, fixture.Store.Saves);
        TestAssert.Equal(2, fixture.Store.Commits);
        await ConflictAsync(() =>
            fixture.Activation.ReissuePortalAsync(
                fixture.TeacherId,
                input with
                {
                    Reason = "Different reason",
                },
                default
            )
        );
        await ConflictAsync(() =>
            fixture.Activation.ReissueAsync(fixture.TeacherId, input, default)
        );
    }

    private static async Task DecisionReplayAsync()
    {
        var fixture = new TeacherPartnershipTestContext(provisioned: false);
        var input = fixture.DecisionInput();
        var first = await fixture.Decisions.DecideAsync(
            fixture.ApplicationId,
            input,
            true,
            default
        );
        var repeated = await fixture.Decisions.DecideAsync(
            fixture.ApplicationId,
            input,
            true,
            default
        );
        TestAssert.Equal(first, repeated);
        TestAssert.Equal(1, fixture.Store.Provisioned.Count);
        TestAssert.Equal<string?>(
            null,
            fixture.Store.Provisioned.Single().DisplayName
        );
        TestAssert.Equal(1, fixture.Store.Grants.Count);
        TestAssert.Equal(1, fixture.Store.Saves);
        TestAssert.Equal(
            true,
            fixture.Store.Events.IndexOf("lock-application")
                < fixture.Store.Events.IndexOf("load-application")
        );
        await ConflictAsync(() =>
            fixture.Decisions.DecideAsync(
                fixture.ApplicationId,
                input with
                {
                    RequestId = Guid.NewGuid(),
                },
                true,
                default
            )
        );
        await ConflictAsync(() =>
            fixture.Decisions.DecideAsync(
                fixture.ApplicationId,
                input with
                {
                    Reason = "Changed reason",
                },
                true,
                default
            )
        );
        await ConflictAsync(() =>
            fixture.Decisions.DecideAsync(
                fixture.ApplicationId,
                input,
                false,
                default
            )
        );
        TestAssert.Equal(2, fixture.Store.Commits);
    }

    private static async Task LegacyApprovalAsync()
    {
        var fixture = new TeacherPartnershipTestContext(
            provisioned: false,
            name: new string('a', 39) + "😀extra"
        );
        var application = fixture.Store.Applications[fixture.ApplicationId];
        var priorActor = Guid.NewGuid();
        var priorTime = TeacherPartnershipTestContext.Now.AddHours(-2);
        application.Approve(
            priorActor,
            application.Rev,
            Guid.NewGuid(),
            priorTime
        );
        var input = fixture.DecisionInput();
        fixture.UseSession(fixture.AdministratorId);
        await fixture.Decisions.DecidePortalAsync(
            fixture.ApplicationId,
            input,
            true,
            default
        );
        var result = fixture.Store.Applications[fixture.ApplicationId];
        TestAssert.Equal(TeacherApplicationStatus.Approved, result.Status);
        TestAssert.Equal<Guid?>(priorActor, result.DecidedBy);
        TestAssert.Equal<DateTimeOffset?>(priorTime, result.DecidedAt);
        TestAssert.Equal(false, input.ExpectedRevision == result.Rev);
        TestAssert.Equal(
            new string('a', 39),
            fixture.Store.Provisioned.Single().DisplayName
        );
        TestAssert.Equal(
            "teachers.application.provision_approved",
            fixture.Store.Audits.Single().Action
        );
    }

    private static async Task GovernedDecisionAuthorityAsync()
    {
        var fixture = new TeacherPartnershipTestContext(provisioned: false);
        fixture.Store.Governance.AuthorityAccount = fixture
            .Store
            .Governance
            .AuthorityAccount with
        {
            Scopes = new HashSet<UserManagementScope>(),
        };
        await TestAssert.UseCaseErrorAsync(
            404,
            "teacher_application.not_found",
            () =>
                fixture.Decisions.DecideAsync(
                    fixture.ApplicationId,
                    fixture.DecisionInput(),
                    true,
                    default
                )
        );
        TestAssert.Equal(
            false,
            fixture.Store.Events.Contains("lock-application")
        );
        fixture.Store.Governance.AuthorityAccount = fixture
            .Store
            .Governance
            .AuthorityAccount with
        {
            Scopes = new HashSet<UserManagementScope>
            {
                UserManagementScope.AllLearners,
            },
        };
        fixture.Store.Governance.Proof = fixture.Store.Governance.Proof with
        {
            StepUpAt = TeacherPartnershipTestContext.Now.AddMinutes(-5),
        };
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.step_up_required",
            () =>
                fixture.Decisions.DecideAsync(
                    fixture.ApplicationId,
                    fixture.DecisionInput(),
                    true,
                    default
                )
        );
        TestAssert.Equal(
            false,
            fixture.Store.Events.Contains("lock-application")
        );
        AssertRolledBack(fixture);
    }

    private static async Task PortalDecisionAuthorityAsync()
    {
        var fixture = new TeacherPartnershipTestContext(provisioned: false);
        fixture.UseSession(fixture.AdministratorId);
        fixture.Store.Governance.ActorGrants.Remove(
            Permissions.TeacherApplicationApprove
        );
        fixture.Store.Governance.Proof = fixture.Store.Governance.Proof with
        {
            StepUpAt = null,
        };
        var input = fixture.DecisionInput();
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.governance_forbidden",
            () =>
                fixture.Decisions.DecideAsync(
                    fixture.ApplicationId,
                    input,
                    true,
                    default
                )
        );
        await fixture.Decisions.DecidePortalAsync(
            fixture.ApplicationId,
            input,
            true,
            default
        );
        TestAssert.Equal(1, fixture.Store.Provisioned.Count);
        fixture.Identity.Current = fixture.Identity.Current with
        {
            Permissions = new HashSet<string> { Permissions.AdminAccess },
        };
        await TestAssert.UseCaseErrorAsync(
            403,
            "academic.application_forbidden",
            () =>
                fixture.Decisions.DecidePortalAsync(
                    fixture.ApplicationId,
                    input,
                    true,
                    default
                )
        );
    }

    private static async Task ProvisioningRollbackAsync()
    {
        var fixture = new TeacherPartnershipTestContext(provisioned: false);
        fixture.Store.RoleTemplate = null;
        fixture.Store.FailOnSave = 1;
        var input = fixture.DecisionInput();
        await ConflictAsync(() =>
            fixture.Decisions.DecideAsync(
                fixture.ApplicationId,
                input,
                true,
                default
            )
        );
        AssertRolledBack(fixture);
        TestAssert.Equal(
            TeacherApplicationStatus.Pending,
            fixture.Store.Applications[fixture.ApplicationId].Status
        );
        TestAssert.Equal(
            input.ExpectedRevision,
            fixture.Store.Applications[fixture.ApplicationId].Rev
        );
        TestAssert.Equal(0, fixture.Store.Provisioned.Count);
        TestAssert.Equal(0, fixture.Store.Links.Count);
        TestAssert.Equal(0, fixture.Store.Grants.Count);
        TestAssert.Equal(0, fixture.Store.Receipts.Count);
        TestAssert.Equal(0, fixture.Store.Governance.Roles.Count);
        TestAssert.Equal(0, fixture.Store.Audits.Count);
    }

    private static async Task RoleTemplateIntegrityAsync()
    {
        var fixture = new TeacherPartnershipTestContext(provisioned: false);
        var valid = fixture.Store.RoleTemplate!;
        foreach (
            var invalid in new[]
            {
                valid with
                {
                    Claims =
                    [
                        new("permission", Permissions.Create),
                        new("permission", Permissions.AdminAccess),
                    ],
                },
                valid with
                {
                    HasActiveGovernanceState = false,
                },
                valid with
                {
                    HasNonTeacherMembers = true,
                },
                valid with
                {
                    GovernedPermissions = new HashSet<string>(),
                },
                valid with
                {
                    GovernedPermissions = valid
                        .GovernedPermissions.Append(Permissions.AdminAccess)
                        .ToHashSet(),
                },
            }
        )
        {
            fixture.Store.RoleTemplate = invalid;
            await ConflictAsync(() =>
                fixture.Roles.RequireAsync(fixture.AdministratorId, default)
            );
        }
        fixture.Store.RoleTemplate = valid;
        TestAssert.Equal(
            valid.Id,
            await fixture.Roles.RequireAsync(fixture.AdministratorId, default)
        );
        TestAssert.Equal(0, fixture.Store.Governance.Roles.Count);
    }

    private static async Task NewRoleTemplateAsync()
    {
        var fixture = new TeacherPartnershipTestContext(provisioned: false);
        fixture.Store.RoleTemplate = null;
        await fixture.Decisions.DecideAsync(
            fixture.ApplicationId,
            fixture.DecisionInput(),
            true,
            default
        );
        var role = fixture.Store.Governance.Roles.Values.Single();
        TestAssert.Equal(PortalRoles.PartnerTeacher, role.Name);
        TestAssert.Equal(false, role.IsArchived);
        var claims = fixture.Store.Governance.Claims[role.Id];
        TestAssert.Equal(1, claims.Legacy.Count);
        TestAssert.Equal(Permissions.Create, claims.Legacy.Single().Value);
        TestAssert.Equal(
            true,
            TeacherPermissionTemplate
                .Grants.ToHashSet()
                .SetEquals(claims.Governed)
        );
        TestAssert.Equal(
            1,
            fixture.Store.Audits.Count(audit =>
                audit.Action == TeacherPermissionTemplate.CreationAuditAction
            )
        );
        TestAssert.Equal(role.Id, fixture.Store.Provisioned.Single().RoleId);
    }

    private static async Task TeacherAccessAsync()
    {
        var fixture = new TeacherPartnershipTestContext();
        var input = fixture.ActivationInput();
        await fixture.Activation.ActivateAsync(
            input,
            input.NewPassword!,
            default
        );
        var name = fixture.Store.Credentials[fixture.TeacherId].UserName!;
        TestAssert.Equal(
            false,
            await fixture.Accounts.LoginAsync(
                name.ToUpperInvariant(),
                input.NewPassword!,
                default
            )
        );
        TestAssert.Equal(0, fixture.Store.SignIns);
        fixture.Store.PermissionsByUser.Add(
            fixture.TeacherId,
            [Permissions.AdminAccess]
        );
        TestAssert.Equal(
            false,
            await fixture.Accounts.LoginAsync(name, input.NewPassword!, default)
        );
        TestAssert.Equal(0, fixture.Store.SignIns);
        fixture.Store.PermissionsByUser[fixture.TeacherId].Clear();
        TestAssert.Equal(
            true,
            await fixture.Accounts.LoginAsync(name, input.NewPassword!, default)
        );
        fixture.UseSession(fixture.TeacherId);
        TestAssert.Equal(
            false,
            (
                await fixture.Accounts.WorkspaceAsync(default)
            ).RecoveryEmailVerified
        );
        fixture.Store.Session = fixture.Store.Session! with
        {
            Stamp = "stale-stamp",
        };
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.partnership_forbidden",
            () => fixture.Accounts.WorkspaceAsync(default)
        );
        fixture.UseSession(fixture.TeacherId);
        fixture.Store.LockedOut.Add(fixture.TeacherId);
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.partnership_forbidden",
            () => fixture.Accounts.WorkspaceAsync(default)
        );
    }

    private static Task ConflictAsync(Func<Task> action) =>
        TestAssert.UseCaseErrorAsync(
            409,
            "identity.activation_conflict",
            action
        );

    private static void AssertRolledBack(TeacherPartnershipTestContext fixture)
    {
        TestAssert.Equal(0, fixture.Store.Commits);
        TestAssert.Equal(false, fixture.Store.LastTransaction!.Committed);
        TestAssert.Equal(true, fixture.Store.LastTransaction.Disposed);
        TestAssert.Equal(true, fixture.Store.Events.Contains("rollback"));
    }
}
