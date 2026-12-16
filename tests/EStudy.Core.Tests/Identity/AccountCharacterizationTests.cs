using System.Text.Json;
using EStudy.Application.Identity;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Provisioning;
using EStudy.Application.Identity.Accounts.Registration;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Identity;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Identity;

internal static class AccountCharacterizationTests
{
    private static readonly Actor Administrator = new(
        Guid.Parse("b2e650aa-4daa-4afc-bdd9-dfa847153816"),
        new HashSet<string>
        {
            Permissions.AdminAccess,
            Permissions.AssignRoles,
        },
        "Admin"
    );
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        9,
        0,
        0,
        TimeSpan.Zero
    );
    private const string Password = "SafePass123!";
    private static readonly RegisterAccountRequest Registration = new(
        "  Lan Nguyễn  ",
        "  LEARNER@Example.com  ",
        Password,
        Password
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Account characterization",
            (
                "Public registration normalizes identity and records learner initialization",
                RegistrationSuccess
            ),
            (
                "Public duplicate registration suppresses enumeration and rolls back races before reset",
                PublicDuplicates
            ),
            (
                "Registration validates before writes and rejects unsafe learner grants",
                RegistrationFailures
            ),
            (
                "Portal and suspension checks run before password sign-in",
                LoginAccess
            ),
            (
                "Teacher usernames and trial accounts retain distinct sign-in eligibility",
                TeacherAndTrialLogin
            ),
            (
                "Administrator identity and permission are rechecked inside the transaction",
                FreshAdministrator
            ),
            (
                "Teacher creation rejects linked or pending learners and preserves account linkage",
                TeacherCreation
            ),
            (
                "Administrator creation enforces a grant ceiling and an available role",
                AdministratorGrants
            ),
            (
                "Admin duplicates are conflicts and failed account writes roll back",
                AdministrationFailures
            ),
            (
                "Unlock preserves no-op rollback and audits the completed transition",
                UnlockSuccess
            ),
            (
                "Unlock rejects stale state and rolls back partially reset credentials",
                UnlockFailures
            ),
            (
                "Staff rename preserves typed profile JSON and checks fresh account kind",
                ProfileRename
            )
        );

    private static AccountTestContext Create() => new(Administrator, Now);

    private static CreateAdminAccountRequest AdminRequest(
        string kind,
        Guid? learnerId = null
    ) =>
        new(
            Administrator.Id,
            kind,
            "New Account",
            "new@example.com",
            Password,
            Password,
            learnerId
        );

    private static async Task RegistrationSuccess()
    {
        var context = Create();
        await context.Authentication.RegisterAsync(Registration, default);
        var account = context.Store.Identities.Values.Single();
        Equal($"l_{account.Id:N}", account.UserName);
        Equal("learner@example.com", account.Email);
        Equal(true, account.EmailConfirmed);
        Equal(true, account.LockoutEnabled);
        Equal("Lan Nguyễn", context.Store.Profiles[account.Id].Name);
        Equal("Learner", context.Store.States[account.Id].AccountKind);
        Equal("Learner", context.Store.AssignedRoles.Single().Role);
        Equal(true, context.Store.LearnerProfiles.Contains(account.Id));
        Equal(account.Id, context.Store.AuthorizationChanges.Single());
        Equal(
            "academic.account.register",
            context.Store.Audits.Single().Action
        );
        Equal(
            "Active",
            context.Store.Audits.Single().Details["activationState"]
        );
        Equal(1, context.Store.Commits);
        Equal(0, context.Store.PasswordSignIns);
    }

    private static async Task PublicDuplicates()
    {
        var context = Create();
        context.Store.CreationResult = AccountIdentityCreationResult.Duplicate;
        await context.Authentication.RegisterAsync(Registration, default);
        Equal(0, context.Store.Commits);
        Equal(0, context.Store.Identities.Count);
        Equal(true, context.Store.LastTransaction!.Disposed);
        context.Store.CreationResult = AccountIdentityCreationResult.Created;
        context.Store.SaveFailure = new DuplicateAccountIdentityException();
        await context.Authentication.RegisterAsync(Registration, default);
        Equal(0, context.Store.Identities.Count);
        Equal(0, context.Store.States.Count);
        Equal(0, context.Store.Audits.Count);
        Equal(1, context.Store.TrackerResets);
        Equal(true, context.Store.ResetAfterDisposal);
        Equal(
            "rollback,reset-tracker",
            string.Join(',', context.Store.Events.TakeLast(2))
        );
    }

    private static async Task RegistrationFailures()
    {
        var context = Create();
        await UseCaseErrorAsync(400, "academic.invalid_display_name", () =>
            context.Authentication.RegisterAsync(
                Registration with
                {
                    Name = "a",
                },
                default
            )
        );
        await UseCaseErrorAsync(400, "academic.invalid_email", () =>
            context.Authentication.RegisterAsync(
                Registration with
                {
                    Email = "Name <email@example.com>",
                },
                default
            )
        );
        await UseCaseErrorAsync(400, "academic.password_mismatch", () =>
            context.Authentication.RegisterAsync(
                Registration with
                {
                    ConfirmPassword = "another password",
                },
                default
            )
        );
        Equal(0, context.Store.Events.Count);
        var safeRole = context.Store.Roles["Learner"];
        context.Store.Roles["Learner"] = safeRole with { ClaimCount = 1 };
        await ThrowsAsync<InvalidOperationException>(() =>
            context.Authentication.RegisterAsync(Registration, default)
        );
        Equal(0, context.Store.IdentityWrites);
        context.Store.Roles["Learner"] = safeRole;
        context.Store.CreationResult =
            AccountIdentityCreationResult.InvalidPassword;
        await UseCaseErrorAsync(400, "academic.invalid_password", () =>
            context.Authentication.RegisterAsync(Registration, default)
        );
        context.Store.CreationResult =
            AccountIdentityCreationResult.InvalidEmail;
        await UseCaseErrorAsync(400, "academic.invalid_email", () =>
            context.Authentication.RegisterAsync(Registration, default)
        );
        Equal(0, context.Store.Commits);
    }

    private static async Task LoginAccess()
    {
        var context = Create();
        var id = context.AddAccount("Admin");
        var credentials = new AccountCredentialsRequest(
            context.Store.Identities[id].Email,
            Password,
            null,
            true
        );
        await UseCaseErrorAsync(401, "academic.invalid_credentials", () =>
            context.Authentication.LoginAsync(credentials, default)
        );
        Equal(0, context.Store.PasswordSignIns);
        await context.Authentication.LoginAsync(
            credentials with
            {
                Portal = "admin",
            },
            default
        );
        Equal(1, context.Store.PasswordSignIns);
        Equal(true, context.Store.LastPersistentSignIn);
        context.Store.States[id] = context.Store.States[id] with
        {
            IsSuspended = true,
        };
        await UseCaseErrorAsync(401, "academic.invalid_credentials", () =>
            context.Authentication.LoginAsync(
                credentials with
                {
                    Portal = "admin",
                },
                default
            )
        );
        Equal(1, context.Store.PasswordSignIns);
        context.Store.States[id] = context.Store.States[id] with
        {
            IsSuspended = false,
        };
        context.Store.SignInSucceeds = false;
        await UseCaseErrorAsync(401, "academic.invalid_credentials", () =>
            context.Authentication.LoginAsync(
                credentials with
                {
                    Portal = "admin",
                },
                default
            )
        );
        Equal(2, context.Store.PasswordSignIns);
    }

    private static async Task TeacherAndTrialLogin()
    {
        var context = Create();
        var teacher = context.AddAccount("Teacher");
        var credentials = new AccountCredentialsRequest(
            context.Store.Identities[teacher].UserName,
            Password,
            null,
            true
        );
        await context.Authentication.LoginAsync(credentials, default);
        Equal(
            "find-name,read-access,password-sign-in",
            string.Join(',', context.Store.Events)
        );
        context.Store.States[teacher] = context.Store.States[teacher] with
        {
            AccountKind = "Learner",
        };
        await UseCaseErrorAsync(401, "academic.invalid_credentials", () =>
            context.Authentication.LoginAsync(credentials, default)
        );
        Equal(1, context.Store.PasswordSignIns);
        context.Store.States[teacher] = context.Store.States[teacher] with
        {
            AccountKind = "Teacher",
        };
        context.Store.Trial = new(teacher, Password);
        await UseCaseErrorAsync(401, "academic.invalid_credentials", () =>
            context.Authentication.LoginTrialAsync(default)
        );
        var learner = context.AddAccount("Learner");
        context.Store.Trial = new(learner, Password);
        await context.Authentication.LoginTrialAsync(default);
        Equal(2, context.Store.PasswordSignIns);
        Equal(false, context.Store.LastPersistentSignIn);
    }

    private static async Task FreshAdministrator()
    {
        var context = Create();
        context.Store.OnBegin = () =>
            context.Identity.Current = Administrator with
            {
                Permissions = new HashSet<string>(),
            };
        await UseCaseErrorAsync(403, "academic.account_admin_forbidden", () =>
            context.Provisioning.AdminCreateAsync(
                Administrator.Id,
                AdminRequest("Learner"),
                default
            )
        );
        Equal(0, context.Store.IdentityWrites);
        Equal(false, context.Store.Events.Contains("read-role"));
        Equal(true, context.Store.LastTransaction!.Disposed);
        var changed = Create();
        await UseCaseErrorAsync(409, "identity.account_changed", () =>
            changed.Provisioning.AdminCreateAsync(
                Administrator.Id,
                AdminRequest("Learner") with
                {
                    ExpectedAccountId = Guid.NewGuid(),
                },
                default
            )
        );
        Equal(false, changed.Store.Events.Contains("read-role"));
    }

    private static async Task TeacherCreation()
    {
        var context = Create();
        var learner = Guid.NewGuid();
        var active = new AccountAccessSnapshot(
            learner,
            "Learner",
            "Active",
            false,
            Guid.NewGuid()
        );
        TeacherLearnerLinkSnapshot[] unavailable =
        [
            new(null, false, []),
            new(active with { IsSuspended = true }, false, []),
            new(active, true, []),
            new(active, false, [TeacherApplicationStatus.Pending]),
            new(active, false, [TeacherApplicationStatus.Approved]),
        ];
        foreach (var candidate in unavailable)
        {
            context.Store.LinkCandidates[learner] = candidate;
            await UseCaseErrorAsync(
                409,
                "academic.learner_link_unavailable",
                () =>
                    context.Provisioning.AdminCreateAsync(
                        Administrator.Id,
                        AdminRequest("Teacher", learner),
                        default
                    )
            );
        }
        Equal(0, context.Store.IdentityWrites);
        context.Store.LinkCandidates[learner] = new(
            active,
            false,
            [TeacherApplicationStatus.Rejected]
        );
        var created = await context.Provisioning.AdminCreateAsync(
            Administrator.Id,
            AdminRequest("Teacher", learner),
            default
        );
        Equal(
            $"t_{created.Id:N}",
            context.Store.Identities[created.Id].UserName
        );
        Equal((learner, created.Id), context.Store.TeacherLinks.Single());
        Equal("Teacher", created.Kind);
        Equal(0, context.Store.LearnerProfiles.Count);
        Equal(
            PortalRoles.CourseCreator,
            context.Store.Audits.Single().Details["role"]
        );
        Equal(1, context.Store.Commits);
    }

    private static async Task AdministratorGrants()
    {
        var context = Create();
        var allowed = context.Store.Roles[PortalRoles.Administrator];
        AccountRoleSnapshot[] forbidden =
        [
            allowed with
            {
                IsArchived = true,
            },
            allowed with
            {
                HasGovernedGrants = true,
            },
            allowed with
            {
                Permissions = new HashSet<string> { Permissions.Publish },
            },
        ];
        foreach (var role in forbidden)
        {
            context.Store.Roles[PortalRoles.Administrator] = role;
            await UseCaseErrorAsync(
                403,
                "academic.account_admin_forbidden",
                () =>
                    context.Provisioning.AdminCreateAsync(
                        Administrator.Id,
                        AdminRequest("Admin"),
                        default
                    )
            );
        }
        Equal(0, context.Store.IdentityWrites);
        context.Store.Roles[PortalRoles.Administrator] = allowed;
        var created = await context.Provisioning.AdminCreateAsync(
            Administrator.Id,
            AdminRequest("Admin"),
            default
        );
        Equal("new@example.com", context.Store.Identities[created.Id].UserName);
        Equal("Admin", context.Store.States[created.Id].AccountKind);
        using var json = JsonDocument.Parse(
            JsonSerializer.Serialize(
                created,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)
            )
        );
        Equal(
            "id,kind",
            string.Join(
                ',',
                json.RootElement.EnumerateObject()
                    .Select(property => property.Name)
            )
        );
    }

    private static async Task AdministrationFailures()
    {
        var context = Create();
        context.Store.CreationResult = AccountIdentityCreationResult.Duplicate;
        await UseCaseErrorAsync(409, "academic.duplicate_account", () =>
            context.Provisioning.AdminCreateAsync(
                Administrator.Id,
                AdminRequest("Learner"),
                default
            )
        );
        context.Store.CreationResult = AccountIdentityCreationResult.Created;
        context.Store.SaveFailure = new DuplicateAccountIdentityException();
        await UseCaseErrorAsync(409, "academic.duplicate_account", () =>
            context.Provisioning.AdminCreateAsync(
                Administrator.Id,
                AdminRequest("Learner"),
                default
            )
        );
        Equal(0, context.Store.TrackerResets);
        Equal(0, context.Store.Identities.Count);
        context.Store.SaveFailure = new IOException("Injected write failure.");
        await ThrowsAsync<IOException>(() =>
            context.Provisioning.AdminCreateAsync(
                Administrator.Id,
                AdminRequest("Learner"),
                default
            )
        );
        Equal(0, context.Store.Identities.Count);
        Equal(0, context.Store.Audits.Count);
        Equal(0, context.Store.Commits);
        Equal(true, context.Store.LastTransaction!.Disposed);
    }

    private static async Task UnlockSuccess()
    {
        var context = Create();
        var id = context.AddAccount("Learner");
        var revision = context.Store.States[id].Revision;
        var request = new UnlockAccountRequest(
            Administrator.Id,
            revision,
            "  Verified owner  "
        );
        await context.Provisioning.UnlockAsync(
            Administrator.Id,
            id,
            request,
            default
        );
        Equal(0, context.Store.Commits);
        Equal(true, context.Store.LastTransaction!.Disposed);
        Equal(false, context.Store.Events.Contains("reset-attempts"));
        context.Store.Lockouts[id] = new(Now.AddMinutes(5), 3);
        await context.Provisioning.UnlockAsync(
            Administrator.Id,
            id,
            request,
            default
        );
        Equal(new AccountLockoutSnapshot(null, 0), context.Store.Lockouts[id]);
        Equal(false, revision == context.Store.States[id].Revision);
        Equal(1, context.Store.Commits);
        var audit = context.Store.Audits.Single();
        Equal("academic.account.unlock", audit.Action);
        Equal(context.Store.States[id].Revision, audit.CorrelationId);
        Equal("Verified owner", audit.Details["reason"]);
        Equal(true, audit.Details["lockedBefore"]);
        Equal(3, audit.Details["failedAttemptsBefore"]);
        Equal(0, context.Store.AuthorizationChanges.Count);
    }

    private static async Task UnlockFailures()
    {
        var context = Create();
        var id = context.AddAccount("Learner");
        var state = context.Store.States[id];
        var locked = new AccountLockoutSnapshot(Now.AddMinutes(5), 3);
        context.Store.Lockouts[id] = locked;
        var request = new UnlockAccountRequest(
            Administrator.Id,
            state.Revision,
            "Verified owner"
        );
        context.Store.ClearLockoutSucceeds = false;
        await UseCaseErrorAsync(409, "academic.account_changed", () =>
            context.Provisioning.UnlockAsync(
                Administrator.Id,
                id,
                request,
                default
            )
        );
        Equal(locked, context.Store.Lockouts[id]);
        Equal(state, context.Store.States[id]);
        Equal(0, context.Store.Audits.Count);
        Equal(0, context.Store.Commits);
        context.Store.Events.Clear();
        await UseCaseErrorAsync(409, "academic.account_changed", () =>
            context.Provisioning.UnlockAsync(
                Administrator.Id,
                id,
                request with
                {
                    Revision = Guid.NewGuid(),
                },
                default
            )
        );
        Equal(false, context.Store.Events.Contains("reset-attempts"));
        context.Store.States[id] = state with { IsSuspended = true };
        await UseCaseErrorAsync(409, "academic.account_inactive", () =>
            context.Provisioning.UnlockAsync(
                Administrator.Id,
                id,
                request,
                default
            )
        );
        Equal(false, context.Store.LastTransaction!.Committed);
    }

    private static async Task ProfileRename()
    {
        var context = Create();
        var id = context.AddAccount("Teacher");
        context.Identity.Current = Administrator with
        {
            Id = id,
            AccountKind = "Teacher",
        };
        await context.Profiles.RenameAsync(
            id,
            new("  Teacher Name  "),
            default
        );
        var account = await context.Profiles.AccountAsync(id, default);
        Equal("Teacher Name", account.Name);
        using var json = JsonDocument.Parse(
            JsonSerializer.Serialize(
                account,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)
            )
        );
        Equal(
            "id,email,name,kind,activationState,isSuspended,joinedAt",
            string.Join(
                ',',
                json.RootElement.EnumerateObject()
                    .Select(property => property.Name)
            )
        );
        context.Identity.Current = context.Identity.Current with
        {
            AccountKind = "Learner",
        };
        await UseCaseErrorAsync(401, "academic.invalid_credentials", () =>
            context.Profiles.RenameAsync(id, new("Changed Name"), default)
        );
        Equal("Teacher Name", context.Store.Profiles[id].Name);
        Equal(false, context.Store.LastTransaction!.Committed);
        await UseCaseErrorAsync(401, "academic.invalid_credentials", () =>
            context.Profiles.AccountAsync(Guid.NewGuid(), default)
        );
    }
}
