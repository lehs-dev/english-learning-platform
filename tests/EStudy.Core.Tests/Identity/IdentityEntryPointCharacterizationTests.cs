using EStudy.Application.Identity;
using EStudy.Application.Identity.Accounts.Registration;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal static class IdentityEntryPointCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Identity entry-point characterization",
            (
                "Email registration commits identity, role and account before generating its token",
                RegistrationOrderingAsync
            ),
            (
                "Registration suppresses both known duplicates and unique-index races after rollback",
                RegistrationDuplicatesAsync
            ),
            (
                "Registration refuses unsafe learner roles before creating credentials",
                RegistrationRoleSafetyAsync
            ),
            (
                "Registration preserves identity error codes and failed role-assignment rollback",
                RegistrationErrorsAsync
            ),
            (
                "Token-provider failure after registration leaves the committed learner intact",
                RegistrationTokenFailureAsync
            ),
            (
                "Confirmation retains legacy account eligibility and rejects malformed tokens before locking",
                ConfirmationEligibilityAsync
            ),
            (
                "Confirmation failure rolls back the email flag and authorization epoch",
                ConfirmationRollbackAsync
            ),
            (
                "Password reset requests suppress unknown, ineligible and throttled users",
                ResetRequestEligibilityAsync
            ),
            (
                "Teacher password reset uses only an independently verified eligible email",
                TeacherResetEligibilityAsync
            ),
            (
                "Password reset decodes before locking and commits Identity changes with the epoch",
                ResetOrderingAsync
            ),
            (
                "Password reset save failure restores password and security stamp",
                ResetRollbackAsync
            ),
            (
                "Teacher recovery requires the current expected eligible teacher",
                RecoveryCurrentTeacherAsync
            ),
            (
                "Existing recovery channels conflict before consuming a throttle permit",
                RecoveryExistingChannelAsync
            ),
            (
                "Teacher recovery rate limits precede password verification",
                RecoveryThrottleAsync
            ),
            (
                "Wrong teacher recovery passwords commit failure counts before returning denial",
                RecoveryPasswordFailureAsync
            ),
            (
                "Unavailable recovery email returns no token and disposes without committing",
                RecoveryEmailCollisionAsync
            ),
            (
                "Recovery links encode after commit and confirmation checks the current channel",
                RecoveryTokenAndConfirmationAsync
            ),
            (
                "Recovery confirmation writes email, epoch and audit atomically",
                RecoveryConfirmationRollbackAsync
            ),
            (
                "Email login retains legacy eligibility and delegates remember-me and lockout",
                EmailLoginAsync
            ),
            (
                "Current actor resolution rereads account status and permissions",
                CurrentActorAsync
            ),
            (
                "Teacher actors require activation, credentials, a link and non-admin grants",
                TeacherActorAsync
            ),
            (
                "Identity operations observe cancellation before framework calls",
                CancellationAsync
            )
        );

    private static async Task RegistrationOrderingAsync()
    {
        var fixture = new IdentityAccessTestContext();
        var result = await fixture.Registration.RegisterLearnerAsync(
            new("new@example.com", "Password1!", null),
            default
        );
        TestAssert.Equal(
            "new@example.com",
            fixture.Store.UserNames[result!.UserId]
        );
        TestAssert.Equal<string?>(
            null,
            fixture.Store.DisplayNames[result.UserId]
        );
        TestAssert.Equal(
            false,
            fixture.Store.Credentials[result.UserId].EmailConfirmed
        );
        TestAssert.Equal("encoded:raw-confirmation", result.Token);
        TestAssert.Equal(
            "begin|read-role|create|assign-role|add-state|epoch|save|commit|confirmation-token|encode",
            string.Join('|', fixture.Store.Events)
        );
        TestAssert.Equal(1L, fixture.Store.Epochs[result.UserId]);
        TestAssert.Equal(true, fixture.Store.LastTransaction!.Disposed);
    }

    private static async Task RegistrationDuplicatesAsync()
    {
        foreach (var failure in new[] { "known", "create-race", "save-race" })
        {
            var fixture = new IdentityAccessTestContext();
            if (failure == "known")
                fixture.Store.CreationResult =
                    AccountIdentityCreationResult.Duplicate;
            fixture.Store.DuplicateOnCreate = failure == "create-race";
            fixture.Store.DuplicateOnSave = failure == "save-race";
            var result = await fixture.Registration.RegisterLearnerAsync(
                new("new@example.com", "Password1!", "Name"),
                default
            );
            TestAssert.Equal<EmailConfirmation?>(null, result);
            AssertRolledBack(fixture);
            TestAssert.Equal(2, fixture.Store.Credentials.Count);
            TestAssert.Equal(
                failure == "known" ? 0 : 1,
                fixture.Store.ResetsAfterFailure
            );
            if (failure != "known")
                TestAssert.Equal(
                    true,
                    fixture.Store.Events.IndexOf("rollback")
                        < fixture.Store.Events.IndexOf("reset-tracking")
                );
            TestAssert.Equal(
                false,
                fixture.Store.Events.Contains("confirmation-token")
            );
        }
    }

    private static async Task RegistrationRoleSafetyAsync()
    {
        var fixture = new IdentityAccessTestContext();
        var valid = fixture.Store.LearnerRole!;
        foreach (
            var role in new[]
            {
                null,
                valid with
                {
                    IsArchived = true,
                },
                valid with
                {
                    ClaimCount = 1,
                },
                valid with
                {
                    HasGovernedGrants = true,
                },
            }
        )
        {
            fixture.Store.LearnerRole = role;
            await TestAssert.ThrowsAsync<InvalidOperationException>(() =>
                fixture.Registration.RegisterLearnerAsync(
                    new("new@example.com", "Password1!", null),
                    default
                )
            );
            TestAssert.Equal(false, fixture.Store.Events.Contains("create"));
            AssertRolledBack(fixture);
        }
    }

    private static async Task RegistrationErrorsAsync()
    {
        foreach (
            var (result, code) in new[]
            {
                (
                    AccountIdentityCreationResult.InvalidEmail,
                    "identity.invalid_email"
                ),
                (
                    AccountIdentityCreationResult.InvalidPassword,
                    "identity.invalid_password"
                ),
            }
        )
        {
            var fixture = new IdentityAccessTestContext();
            fixture.Store.CreationResult = result;
            await TestAssert.UseCaseErrorAsync(400, code, () =>
                fixture.Registration.RegisterLearnerAsync(
                    new("new@example.com", "Password1!", null),
                    default
                )
            );
            AssertRolledBack(fixture);
        }
        var assignment = new IdentityAccessTestContext();
        assignment.Store.RoleAssignmentSucceeds = false;
        await TestAssert.ThrowsAsync<InvalidOperationException>(() =>
            assignment.Registration.RegisterLearnerAsync(
                new("new@example.com", "Password1!", null),
                default
            )
        );
        AssertRolledBack(assignment);
        TestAssert.Equal(2, assignment.Store.Credentials.Count);
        TestAssert.Equal(0, assignment.Store.Epochs.Count);
    }

    private static async Task RegistrationTokenFailureAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.Store.FailConfirmationToken = true;
        await TestAssert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Registration.RegisterLearnerAsync(
                new("new@example.com", "Password1!", null),
                default
            )
        );
        TestAssert.Equal(1, fixture.Store.Commits);
        TestAssert.Equal(3, fixture.Store.Credentials.Count);
        TestAssert.Equal(1, fixture.Store.Epochs.Count);
        TestAssert.Equal(true, fixture.Store.LastTransaction!.Disposed);
    }

    private static async Task ConfirmationEligibilityAsync()
    {
        var fixture = new IdentityAccessTestContext();
        TestAssert.Equal(
            false,
            await fixture.Registration.ConfirmEmailAsync(
                fixture.LearnerId,
                "malformed",
                default
            )
        );
        TestAssert.Equal(false, fixture.Store.Events.Contains("begin"));
        fixture.Store.Credentials[fixture.LearnerId] = fixture
            .Store
            .Credentials[fixture.LearnerId] with
        {
            EmailConfirmed = false,
        };
        fixture.Store.Accounts.Remove(fixture.LearnerId);
        TestAssert.Equal(
            "encoded:raw-confirmation",
            (
                await fixture.Registration.GetConfirmationAsync(
                    "learner@example.com",
                    default
                )
            )!.Token
        );
        TestAssert.Equal(
            true,
            await fixture.Registration.ConfirmEmailAsync(
                fixture.LearnerId,
                "encoded:confirm-token",
                default
            )
        );
        TestAssert.Equal(
            true,
            fixture.Store.Events.Contains("confirm:confirm-token")
        );
        var pending = new IdentityAccessTestContext();
        pending.Store.Credentials[pending.LearnerId] = pending
            .Store
            .Credentials[pending.LearnerId] with
        {
            EmailConfirmed = false,
        };
        pending.Store.Accounts[pending.LearnerId] = pending.Store.Accounts[
            pending.LearnerId
        ] with
        {
            ActivationState = "PendingActivation",
        };
        TestAssert.Equal(
            true,
            await pending.Registration.ConfirmEmailAsync(
                pending.LearnerId,
                "encoded:confirm-token",
                default
            )
        );
        pending.Store.Credentials[pending.LearnerId] = pending
            .Store
            .Credentials[pending.LearnerId] with
        {
            EmailConfirmed = false,
        };
        pending.Store.Accounts[pending.LearnerId] = pending.Store.Accounts[
            pending.LearnerId
        ] with
        {
            AccountKind = "Teacher",
        };
        TestAssert.Equal<EmailConfirmation?>(
            null,
            await pending.Registration.GetConfirmationAsync(
                "learner@example.com",
                default
            )
        );
    }

    private static async Task ConfirmationRollbackAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.Store.Credentials[fixture.LearnerId] = fixture
            .Store
            .Credentials[fixture.LearnerId] with
        {
            EmailConfirmed = false,
        };
        fixture.Store.FailSave = true;
        await TestAssert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Registration.ConfirmEmailAsync(
                fixture.LearnerId,
                "encoded:confirm-token",
                default
            )
        );
        AssertRolledBack(fixture);
        TestAssert.Equal(
            false,
            fixture.Store.Credentials[fixture.LearnerId].EmailConfirmed
        );
        TestAssert.Equal(0, fixture.Store.Epochs.Count);
    }

    private static async Task ResetRequestEligibilityAsync()
    {
        var fixture = new IdentityAccessTestContext();
        TestAssert.Equal<PasswordResetLink?>(
            null,
            await fixture.PasswordReset.RequestResetAsync(
                "unknown@example.com",
                default
            )
        );
        fixture.Store.Accounts[fixture.LearnerId] = fixture.Store.Accounts[
            fixture.LearnerId
        ] with
        {
            IsSuspended = true,
        };
        TestAssert.Equal<PasswordResetLink?>(
            null,
            await fixture.PasswordReset.RequestResetAsync(
                "learner@example.com",
                default
            )
        );
        TestAssert.Equal(
            false,
            fixture.Store.Events.Any(value =>
                value.StartsWith("limit:", StringComparison.Ordinal)
            )
        );
        fixture.Store.Accounts.Remove(fixture.LearnerId);
        fixture.Store.LimiterAllows = false;
        TestAssert.Equal<PasswordResetLink?>(
            null,
            await fixture.PasswordReset.RequestResetAsync(
                "learner@example.com",
                default
            )
        );
        TestAssert.Equal(false, fixture.Store.Events.Contains("reset-token"));
        fixture.Store.LimiterAllows = true;
        TestAssert.Equal(
            "encoded:raw-reset",
            (
                await fixture.PasswordReset.RequestResetAsync(
                    "learner@example.com",
                    default
                )
            )!.Token
        );
        TestAssert.Equal(0, fixture.Store.Commits);
    }

    private static async Task TeacherResetEligibilityAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.VerifyTeacherEmail();
        fixture.Store.TeacherLinks.Clear();
        TestAssert.Equal<PasswordResetLink?>(
            null,
            await fixture.PasswordReset.RequestResetAsync(
                "teacher@example.com",
                default
            )
        );
        fixture.Store.TeacherLinks.Add(fixture.TeacherId);
        fixture.Store.Grants.Add(fixture.TeacherId, [Permissions.AdminAccess]);
        TestAssert.Equal<PasswordResetLink?>(
            null,
            await fixture.PasswordReset.RequestResetAsync(
                "teacher@example.com",
                default
            )
        );
        fixture.Store.Grants[fixture.TeacherId].Clear();
        var link = await fixture.PasswordReset.RequestResetAsync(
            "teacher@example.com",
            default
        );
        TestAssert.Equal(fixture.TeacherId, link!.UserId);
        TestAssert.Equal("teacher@example.com", link.Email);
        fixture.Store.Credentials[fixture.TeacherId] = fixture
            .Store
            .Credentials[fixture.TeacherId] with
        {
            EmailConfirmed = false,
        };
        TestAssert.Equal<PasswordResetLink?>(
            null,
            await fixture.PasswordReset.RequestResetAsync(
                "teacher@example.com",
                default
            )
        );
        TestAssert.Equal(
            fixture.LearnerId,
            (
                await fixture.PasswordReset.RequestResetAsync(
                    "learner@example.com",
                    default
                )
            )!.UserId
        );
    }

    private static async Task ResetOrderingAsync()
    {
        var fixture = new IdentityAccessTestContext();
        TestAssert.Equal<string?>(
            null,
            await fixture.PasswordReset.ResetAsync(
                fixture.LearnerId,
                "malformed",
                "NewPassword1!",
                default
            )
        );
        TestAssert.Equal(false, fixture.Store.Events.Contains("begin"));
        fixture.Store.Events.Clear();
        var email = await fixture.PasswordReset.ResetAsync(
            fixture.LearnerId,
            "encoded:reset-token",
            "NewPassword1!",
            default
        );
        TestAssert.Equal("learner@example.com", email);
        TestAssert.Equal(
            "decode|begin|load-id|load-state|reset-password:reset-token|epoch|save|commit",
            string.Join('|', fixture.Store.Events)
        );
        TestAssert.Equal(
            "NewPassword1!",
            fixture.Store.Passwords[fixture.LearnerId]
        );
        TestAssert.Equal(
            "reset-stamp",
            fixture.Store.Credentials[fixture.LearnerId].SecurityStamp
        );
        TestAssert.Equal(1L, fixture.Store.Epochs[fixture.LearnerId]);
    }

    private static async Task ResetRollbackAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.Store.ResetSucceeds = false;
        TestAssert.Equal<string?>(
            null,
            await fixture.PasswordReset.ResetAsync(
                fixture.LearnerId,
                "encoded:reset-token",
                "NewPassword1!",
                default
            )
        );
        AssertRolledBack(fixture);
        fixture.Store.ResetSucceeds = true;
        fixture.Store.FailSave = true;
        await TestAssert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.PasswordReset.ResetAsync(
                fixture.LearnerId,
                "encoded:reset-token",
                "NewPassword1!",
                default
            )
        );
        AssertRolledBack(fixture);
        TestAssert.Equal(
            "LearnerPassword1!",
            fixture.Store.Passwords[fixture.LearnerId]
        );
        TestAssert.Equal(
            "learner-stamp",
            fixture.Store.Credentials[fixture.LearnerId].SecurityStamp
        );
        TestAssert.Equal(0, fixture.Store.Epochs.Count);
    }

    private static async Task RecoveryCurrentTeacherAsync()
    {
        var fixture = new IdentityAccessTestContext();
        await TestAssert.UseCaseErrorAsync(
            409,
            "identity.recovery_conflict",
            () =>
                fixture.TeacherRecovery.BeginAsync(
                    Guid.NewGuid(),
                    "new@example.com",
                    "TeacherPassword1!",
                    default
                )
        );
        fixture.Store.Session = fixture.Store.Session! with { Stamp = "stale" };
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.governance_forbidden",
            () =>
                fixture.TeacherRecovery.BeginAsync(
                    fixture.TeacherId,
                    "new@example.com",
                    "TeacherPassword1!",
                    default
                )
        );
        TestAssert.Equal(
            false,
            fixture.Store.Events.Any(value =>
                value.StartsWith("limit:", StringComparison.Ordinal)
            )
        );
        AssertRolledBack(fixture);
    }

    private static async Task RecoveryExistingChannelAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.Store.Credentials[fixture.TeacherId] = fixture
            .Store
            .Credentials[fixture.TeacherId] with
        {
            Email = "unverified@example.com",
        };
        await TestAssert.UseCaseErrorAsync(
            409,
            "identity.recovery_conflict",
            () =>
                fixture.TeacherRecovery.BeginAsync(
                    fixture.TeacherId,
                    "new@example.com",
                    "TeacherPassword1!",
                    default
                )
        );
        TestAssert.Equal(
            false,
            fixture.Store.Events.Any(value =>
                value.StartsWith("limit:", StringComparison.Ordinal)
            )
        );
        AssertRolledBack(fixture);
    }

    private static async Task RecoveryThrottleAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.Store.LimiterAllows = false;
        await TestAssert.UseCaseErrorAsync(
            429,
            "identity.recovery_rate_limited",
            () =>
                fixture.TeacherRecovery.BeginAsync(
                    fixture.TeacherId,
                    "new@example.com",
                    "TeacherPassword1!",
                    default
                )
        );
        TestAssert.Equal(
            false,
            fixture.Store.Events.Contains("verify-password")
        );
        AssertRolledBack(fixture);
    }

    private static async Task RecoveryPasswordFailureAsync()
    {
        var fixture = new IdentityAccessTestContext();
        await TestAssert.UseCaseErrorAsync(
            403,
            "identity.reauthentication_failed",
            () =>
                fixture.TeacherRecovery.BeginAsync(
                    fixture.TeacherId,
                    "new@example.com",
                    "WrongPassword1!",
                    default
                )
        );
        TestAssert.Equal(1, fixture.Store.Commits);
        TestAssert.Equal(0, fixture.Store.Saves);
        TestAssert.Equal(1, fixture.Store.Failures[fixture.TeacherId]);
        TestAssert.Equal(false, fixture.Store.Events.Contains("email-exists"));
        TestAssert.Equal(true, fixture.Store.LastTransaction!.Disposed);
        var failedWrite = new IdentityAccessTestContext();
        failedWrite.Store.FailureWriteSucceeds = false;
        await TestAssert.UseCaseErrorAsync(
            409,
            "identity.recovery_conflict",
            () =>
                failedWrite.TeacherRecovery.BeginAsync(
                    failedWrite.TeacherId,
                    "new@example.com",
                    "WrongPassword1!",
                    default
                )
        );
        AssertRolledBack(failedWrite);
    }

    private static async Task RecoveryEmailCollisionAsync()
    {
        var fixture = new IdentityAccessTestContext();
        var link = await fixture.TeacherRecovery.BeginAsync(
            fixture.TeacherId,
            "learner@example.com",
            "TeacherPassword1!",
            default
        );
        TestAssert.Equal<TeacherRecoveryLink?>(null, link);
        AssertRolledBack(fixture);
        TestAssert.Equal(
            false,
            fixture.Store.Events.Contains("email-change-token")
        );
        TestAssert.Equal(
            true,
            fixture.Store.Events.Contains("limit:" + fixture.TeacherId)
        );
    }

    private static async Task RecoveryTokenAndConfirmationAsync()
    {
        var fixture = new IdentityAccessTestContext();
        var result = await fixture.TeacherRecovery.BeginAsync(
            fixture.TeacherId,
            "new@example.com",
            "TeacherPassword1!",
            default
        );
        TestAssert.Equal("encoded:raw-email-change", result!.Token);
        TestAssert.Equal(
            true,
            fixture.Store.Events.IndexOf("email-change-token")
                < fixture.Store.Events.IndexOf("commit")
        );
        TestAssert.Equal(
            true,
            fixture.Store.Events.IndexOf("commit")
                < fixture.Store.Events.IndexOf("encode")
        );
        var invalid = new IdentityAccessTestContext();
        await TestAssert.UseCaseErrorAsync(
            400,
            "identity.invalid_confirmation",
            () =>
                invalid.TeacherRecovery.ConfirmAsync(
                    invalid.TeacherId,
                    "new@example.com",
                    "malformed",
                    default
                )
        );
        TestAssert.Equal(false, invalid.Store.Events.Contains("begin"));
        await TestAssert.UseCaseErrorAsync(
            400,
            "identity.invalid_confirmation",
            () =>
                invalid.TeacherRecovery.ConfirmAsync(
                    invalid.TeacherId,
                    "learner@example.com",
                    "encoded:email-token",
                    default
                )
        );
        TestAssert.Equal(
            false,
            invalid.Store.Events.Contains("change-email:email-token")
        );
    }

    private static async Task RecoveryConfirmationRollbackAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.Store.FailSave = true;
        await TestAssert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.TeacherRecovery.ConfirmAsync(
                fixture.TeacherId,
                "new@example.com",
                "encoded:email-token",
                default
            )
        );
        AssertRolledBack(fixture);
        TestAssert.Equal<string?>(
            null,
            fixture.Store.Credentials[fixture.TeacherId].Email
        );
        TestAssert.Equal(0, fixture.Store.Epochs.Count);
        TestAssert.Equal(0, fixture.Store.Audits.Count);
        fixture.Store.FailSave = false;
        await fixture.TeacherRecovery.ConfirmAsync(
            fixture.TeacherId,
            "new@example.com",
            "encoded:email-token",
            default
        );
        TestAssert.Equal(
            true,
            fixture.Store.Credentials[fixture.TeacherId].EmailConfirmed
        );
        TestAssert.Equal(1L, fixture.Store.Epochs[fixture.TeacherId]);
        TestAssert.Equal(
            "teachers.recovery.verify",
            fixture.Store.Audits.Single().Action
        );
        TestAssert.Equal<object?>(
            "independent_email",
            fixture.Store.Audits.Single().Details["channel"]
        );
        TestAssert.Equal(1, fixture.Store.Commits);
    }

    private static async Task EmailLoginAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.Store.Accounts.Remove(fixture.LearnerId);
        TestAssert.Equal(
            true,
            await fixture.Access.LoginAsync(
                "learner@example.com",
                "LearnerPassword1!",
                true,
                default
            )
        );
        TestAssert.Equal<bool?>(true, fixture.Store.LastRememberMe);
        fixture.VerifyTeacherEmail();
        TestAssert.Equal(
            false,
            await fixture.Access.LoginAsync(
                "teacher@example.com",
                "TeacherPassword1!",
                false,
                default
            )
        );
        TestAssert.Equal(1, fixture.Store.SignIns);
        fixture.Store.Credentials[fixture.LearnerId] = fixture
            .Store
            .Credentials[fixture.LearnerId] with
        {
            EmailConfirmed = false,
        };
        TestAssert.Equal(
            false,
            await fixture.Access.LoginAsync(
                "learner@example.com",
                "LearnerPassword1!",
                false,
                default
            )
        );
        TestAssert.Equal(1, fixture.Store.SignIns);
    }

    private static async Task CurrentActorAsync()
    {
        var fixture = new IdentityAccessTestContext();
        fixture.Store.Grants.Add(fixture.LearnerId, [Permissions.Create]);
        var first = await fixture.Access.GetActorAsync(
            fixture.LearnerId,
            default
        );
        TestAssert.Equal(true, first!.Has(Permissions.Create));
        fixture.Store.Grants[fixture.LearnerId] = [];
        TestAssert.Equal(
            false,
            (
                await fixture.Access.GetActorAsync(fixture.LearnerId, default)
            )!.Has(Permissions.Create)
        );
        fixture.Store.Accounts[fixture.LearnerId] = fixture.Store.Accounts[
            fixture.LearnerId
        ] with
        {
            IsSuspended = true,
        };
        TestAssert.Equal<Actor?>(
            null,
            await fixture.Access.GetActorAsync(fixture.LearnerId, default)
        );
        fixture.Store.Accounts.Remove(fixture.LearnerId);
        TestAssert.Equal(
            "Learner",
            (
                await fixture.Access.GetActorAsync(fixture.LearnerId, default)
            )!.AccountKind
        );
        fixture.Store.LockedOut.Add(fixture.LearnerId);
        TestAssert.Equal<Actor?>(
            null,
            await fixture.Access.GetActorAsync(fixture.LearnerId, default)
        );
    }

    private static async Task TeacherActorAsync()
    {
        foreach (
            var fault in new[]
            {
                "none",
                "activation",
                "link",
                "admin",
                "password",
                "stamp",
            }
        )
        {
            var fixture = new IdentityAccessTestContext();
            if (fault == "activation")
                fixture.Store.Accounts[fixture.TeacherId] = fixture
                    .Store
                    .Accounts[fixture.TeacherId] with
                {
                    ActivatedAt = null,
                };
            if (fault == "link")
                fixture.Store.TeacherLinks.Clear();
            if (fault == "admin")
                fixture.Store.Grants.Add(
                    fixture.TeacherId,
                    [Permissions.AdminAccess]
                );
            if (fault == "password")
                fixture.Store.Credentials[fixture.TeacherId] = fixture
                    .Store
                    .Credentials[fixture.TeacherId] with
                {
                    HasPassword = false,
                };
            if (fault == "stamp")
                fixture.Store.Credentials[fixture.TeacherId] = fixture
                    .Store
                    .Credentials[fixture.TeacherId] with
                {
                    SecurityStamp = " ",
                };
            var actor = await fixture.Access.GetActorAsync(
                fixture.TeacherId,
                default
            );
            TestAssert.Equal(fault == "none", actor is not null);
        }
    }

    private static async Task CancellationAsync()
    {
        var fixture = new IdentityAccessTestContext();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await TestAssert.ThrowsAsync<OperationCanceledException>(() =>
            fixture.Access.LoginAsync(
                "learner@example.com",
                "LearnerPassword1!",
                false,
                cancellation.Token
            )
        );
        await TestAssert.ThrowsAsync<OperationCanceledException>(() =>
            fixture.Access.GetActorAsync(fixture.LearnerId, cancellation.Token)
        );
        await TestAssert.ThrowsAsync<OperationCanceledException>(() =>
            fixture.PasswordReset.RequestResetAsync(
                "learner@example.com",
                cancellation.Token
            )
        );
        await TestAssert.ThrowsAsync<OperationCanceledException>(() =>
            fixture.Registration.GetConfirmationAsync(
                "learner@example.com",
                cancellation.Token
            )
        );
        TestAssert.Equal(0, fixture.Store.Events.Count);
        await fixture.Access.LogoutAsync(default);
        TestAssert.Equal("sign-out", fixture.Store.Events.Single());
    }

    private static void AssertRolledBack(IdentityAccessTestContext fixture)
    {
        TestAssert.Equal(0, fixture.Store.Commits);
        TestAssert.Equal(false, fixture.Store.LastTransaction!.Committed);
        TestAssert.Equal(true, fixture.Store.LastTransaction.Disposed);
        TestAssert.Equal(true, fixture.Store.Events.Contains("rollback"));
    }
}
