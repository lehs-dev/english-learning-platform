using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Identity;
using static EStudy.Core.Tests.Identity.InMemoryAdminMfa;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Identity;

internal static class AdminMfaCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Administrator MFA characterization",
            (
                "MFA requires current eligible administrator identity",
                CurrentIdentity
            ),
            (
                "MFA preserves operation and enrollment conflicts",
                OperationState
            ),
            (
                "Invalid MFA passwords commit the denied attempt before throwing",
                DeniedPassword
            ),
            (
                "MFA rate limits use the strict five-minute window",
                AttemptWindow
            ),
            (
                "Starting verification rebinds the session without password or new secret",
                StartVerification
            ),
            (
                "Verification on the same binding replaces a pending rotation and keeps its proof",
                VerifyOnSameBinding
            ),
            (
                "Enrollment reveals its setup key after commit and disposes the secret",
                EnrollmentSecretLifetime
            ),
            (
                "Enrollment disposes its secret on save and commit failures",
                FailedEnrollmentSecretLifetime
            ),
            (
                "Expired or unbound MFA challenges fail before consuming credentials",
                ChallengeBinding
            ),
            (
                "Invalid new factors never spend old recovery codes during rotation",
                InvalidRotation
            ),
            (
                "Successful rotation advances the epoch and issues proof atomically",
                SuccessfulRotation
            ),
            (
                "Successful enrollment returns recovery codes once and binds the new epoch",
                SuccessfulEnrollment
            ),
            (
                "A previously accepted TOTP step cannot verify a later challenge",
                TotpReplay
            ),
            (
                "Recovery codes are consumed once without resetting failures",
                RecoveryReplay
            ),
            (
                "MFA proof and step-up time boundaries remain exact",
                ProofBoundaries
            ),
            (
                "MFA status uses a read transaction without saving changes",
                ReadStatus
            ),
            (
                "Workspace MFA checks authority inside the same transaction",
                WorkspaceAuthority
            ),
            (
                "Revocation only clears the authenticated session owned by the account",
                RevokeSession
            )
        );

    private static async Task CurrentIdentity()
    {
        var missing = new InMemoryAdminMfa { Identity = null };
        await UseCaseErrorAsync(401, "identity.invalid_session", () =>
            missing.Service().StatusAsync(default)
        );
        Equal(0, missing.Commits);

        foreach (
            var account in new AdminMfaAccount?[]
            {
                null,
                new(
                    true,
                    true,
                    "stamp",
                    false,
                    null,
                    "Teacher",
                    "Active",
                    Now.AddDays(-1),
                    false
                ),
                new(
                    true,
                    false,
                    "stamp",
                    false,
                    null,
                    "Admin",
                    "Active",
                    Now.AddDays(-1),
                    false
                ),
                new(
                    true,
                    true,
                    "changed",
                    false,
                    null,
                    "Admin",
                    "Active",
                    Now.AddDays(-1),
                    false
                ),
                new(
                    true,
                    true,
                    "stamp",
                    true,
                    Now.AddTicks(1),
                    "Admin",
                    "Active",
                    Now.AddDays(-1),
                    false
                ),
                new(
                    true,
                    true,
                    "stamp",
                    false,
                    null,
                    "Admin",
                    "Active",
                    Now.AddDays(-1),
                    true
                ),
            }
        )
        {
            var facts = new InMemoryAdminMfa { Account = account };
            await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
                facts.Service().StatusAsync(default)
            );
            Equal(0, facts.Saves);
        }

        var denied = new InMemoryAdminMfa { Grants = [] };
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            denied.Service().StatusAsync(default)
        );
        var swapped = new InMemoryAdminMfa();
        await UseCaseErrorAsync(401, "identity.invalid_session", () =>
            swapped
                .Service()
                .StartAsync(new("Enroll", "password", Guid.NewGuid()), default)
        );
        Equal(false, swapped.Events.Contains("failure-history"));
    }

    private static async Task OperationState()
    {
        foreach (
            var (operation, enrolled) in new[]
            {
                ("Enroll", true),
                ("Rotate", false),
                ("Verify", false),
                ("enroll", false),
            }
        )
        {
            var facts = new InMemoryAdminMfa();
            if (enrolled)
                facts.Factor = new(UserId, "old-factor", 99);
            await UseCaseErrorAsync(409, "identity.mfa_state_changed", () =>
                facts
                    .Service()
                    .StartAsync(new(operation, "password", UserId), default)
            );
            Equal(false, facts.Events.Contains("failure-history"));
            Equal(0, facts.Commits);
        }
    }

    private static async Task DeniedPassword()
    {
        var facts = new InMemoryAdminMfa { PasswordAccepted = false };
        await UseCaseErrorAsync(403, "identity.mfa_invalid_credential", () =>
            facts
                .Service()
                .StartAsync(
                    new("Enroll", "incorrect-password", UserId),
                    default
                )
        );
        Equal(1, facts.Failures.Count);
        Equal(Now, facts.Failures[0]);
        Equal(1, facts.Saves);
        Equal(1, facts.Commits);
        Equal("identity.mfa.denied", facts.Audits.Single().Action);
        Equal("Denied", facts.Audits.Single().Outcome);
        Equal(
            "invalid_credential",
            facts.Audits.Single().SafeDetails["reason"]
        );
        Equal(1, facts.Audits.Single().SafeDetails.Count);
        Equal(
            true,
            facts.Events.IndexOf("audit:Denied") < facts.Events.IndexOf("save")
        );
        Equal(
            true,
            facts.Events.IndexOf("save") < facts.Events.IndexOf("commit")
        );
        Equal(false, facts.Events.Contains("rollback"));
        Equal<TestAdminMfaEnrollmentSecret?>(null, facts.LastSecret);

        var tooLong = new InMemoryAdminMfa();
        await UseCaseErrorAsync(403, "identity.mfa_invalid_credential", () =>
            tooLong
                .Service()
                .StartAsync(
                    new("Enroll", new string('x', 1025), UserId),
                    default
                )
        );
        Equal(0, tooLong.PasswordChecks);
        Equal(1, tooLong.Commits);
    }

    private static async Task AttemptWindow()
    {
        var facts = new InMemoryAdminMfa();
        facts.Failures.AddRange(Enumerable.Repeat(Now.AddMinutes(-1), 4));
        facts.Failures.Add(Now.AddMinutes(-5));
        await facts
            .Service()
            .StartAsync(new("Enroll", "password", UserId), default);
        Equal(1, facts.Commits);
        Equal(5, facts.Failures.Count);

        var denied = new InMemoryAdminMfa { PasswordAccepted = false };
        var boundary = Now.AddMinutes(-5);
        denied.Failures.AddRange([boundary, boundary.AddTicks(1)]);
        await UseCaseErrorAsync(403, "identity.mfa_invalid_credential", () =>
            denied.Service().StartAsync(new("Enroll", "wrong", UserId), default)
        );
        Equal(2, denied.Failures.Count);
        Equal(boundary.AddTicks(1), denied.Failures[0]);
        Equal(Now, denied.Failures[1]);

        var limited = new InMemoryAdminMfa();
        limited.Failures.AddRange(
            Enumerable.Repeat(Now.AddMinutes(-5).AddTicks(1), 5)
        );
        await UseCaseErrorAsync(429, "identity.mfa_rate_limited", () =>
            limited
                .Service()
                .StartAsync(new("Enroll", "password", UserId), default)
        );
        Equal(0, limited.PasswordChecks);
        Equal(0, limited.Saves);
        Equal(0, limited.Commits);
        Equal(0, limited.Audits.Count);
    }

    private static async Task StartVerification()
    {
        var facts = new InMemoryAdminMfa { PasswordAccepted = false };
        facts.SetChallenge();
        facts.Session = facts.Session! with
        {
            AuthorizationEpoch = 6,
            ProofIssuedAt = Now,
            ProofExpiresAt = Now.AddHours(1),
            StepUpAt = Now,
        };
        var challenge = await facts
            .Service()
            .StartAsync(new("Verify", null, UserId), default);
        Equal(0, facts.PasswordChecks);
        Equal<TestAdminMfaEnrollmentSecret?>(null, facts.LastSecret);
        Equal<string?>(null, challenge.SetupKey);
        Equal(Now.AddMinutes(5), challenge.ExpiresAt);
        Equal(7L, facts.Session!.AuthorizationEpoch);
        Equal<DateTimeOffset?>(null, facts.Session.ProofIssuedAt);
        Equal<DateTimeOffset?>(null, facts.Session.PasswordVerifiedAt);
        Equal<string?>(null, facts.Session.PendingProtectedSecret);
        Equal(2, facts.SessionWrites.Count);
        var rebound = facts.SessionWrites.First();
        Equal(7L, rebound.AuthorizationEpoch);
        Equal<Guid?>(null, rebound.ChallengeId);
        Equal<DateTimeOffset?>(null, rebound.ProofIssuedAt);
    }

    private static async Task VerifyOnSameBinding()
    {
        var facts = new InMemoryAdminMfa();
        facts.SetChallenge("Rotate");
        facts.Session = facts.Session! with
        {
            ProofIssuedAt = Now.AddMinutes(-1),
            ProofExpiresAt = Now.AddHours(1),
            StepUpAt = Now.AddMinutes(-1),
        };
        var challenge = await facts
            .Service()
            .StartAsync(new("Verify", null, UserId), default);
        var session = facts.SessionWrites.Single();
        Equal<Guid?>(challenge.ChallengeId, session.ChallengeId);
        Equal("Verify", session.ChallengeKind);
        Equal<string?>(null, session.PendingProtectedSecret);
        Equal<DateTimeOffset?>(null, session.PasswordVerifiedAt);
        Equal<DateTimeOffset?>(Now.AddMinutes(-1), session.ProofIssuedAt);
        Equal<DateTimeOffset?>(Now.AddHours(1), session.ProofExpiresAt);
        Equal<DateTimeOffset?>(Now.AddMinutes(-1), session.StepUpAt);
    }

    private static async Task EnrollmentSecretLifetime()
    {
        var facts = new InMemoryAdminMfa();
        var challenge = await facts
            .Service()
            .StartAsync(new("Enroll", "password", UserId), default);
        Equal("setup-key", challenge.SetupKey);
        Equal(1, facts.LastSecret!.SetupReads);
        Equal(true, facts.LastSecret.Disposed);
        Equal(
            true,
            facts.Events.IndexOf("commit")
                < facts.Events.IndexOf("reveal-setup-key")
        );
        Equal(
            true,
            facts.Events.IndexOf("reveal-setup-key")
                < facts.Events.IndexOf("dispose-secret")
        );
        Equal("new-factor", facts.Session!.PendingProtectedSecret);
    }

    private static async Task FailedEnrollmentSecretLifetime()
    {
        foreach (var failSave in new[] { true, false })
        {
            var facts = new InMemoryAdminMfa
            {
                FailSave = failSave,
                FailCommit = !failSave,
            };
            await ThrowsAsync<IOException>(() =>
                facts
                    .Service()
                    .StartAsync(new("Enroll", "password", UserId), default)
            );
            Equal(true, facts.LastSecret!.Disposed);
            Equal(0, facts.LastSecret.SetupReads);
            Equal(0, facts.Commits);
            Equal<AdminMfaSessionState?>(null, facts.Session);
            Equal(true, facts.Events.Contains("rollback"));
        }
    }

    private static async Task ChallengeBinding()
    {
        foreach (
            var change in new Func<AdminMfaSessionState, AdminMfaSessionState>[]
            {
                session => session with { ChallengeExpiresAt = Now },
                session => session with { ChallengeId = Guid.NewGuid() },
                session => session with { AuthorizationEpoch = 6 },
                session => session with { SecurityStamp = "stale" },
                session => session with { UserId = Guid.NewGuid() },
                session => session with { RevokedAt = Now },
            }
        )
        {
            var facts = new InMemoryAdminMfa();
            facts.SetChallenge();
            var input = facts.Verification();
            facts.Session = change(facts.Session!);
            await UseCaseErrorAsync(409, "identity.mfa_challenge_expired", () =>
                facts.Service().VerifyAsync(input, default)
            );
            Equal(false, facts.Events.Contains("failure-history"));
            Equal(0, facts.PreviouslyAcceptedSteps.Count);
            Equal(0, facts.Commits);
        }
    }

    private static async Task InvalidRotation()
    {
        var facts = new InMemoryAdminMfa();
        facts.SetChallenge("Rotate");
        await UseCaseErrorAsync(403, "identity.mfa_invalid_credential", () =>
            facts
                .Service()
                .VerifyAsync(
                    facts.Verification(
                        "wrong-new-code",
                        "totp",
                        RecoveryCode,
                        "recovery"
                    ),
                    default
                )
        );
        Equal(0, facts.RecoveryConsumptions);
        Equal(true, facts.RecoveryCodes.Contains(RecoveryCode));
        Equal(0, facts.Replacements);
        Equal(7L, facts.Epoch);
        Equal(1, facts.Failures.Count);
        Equal(1, facts.Commits);
    }

    private static async Task SuccessfulRotation()
    {
        var facts = new InMemoryAdminMfa();
        facts.Identity = facts.Identity! with { ExpiresAt = Now.AddHours(2) };
        facts.Failures.Add(Now.AddMinutes(-1));
        facts.SetChallenge("Rotate");
        var result = await facts
            .Service()
            .VerifyAsync(
                facts.Verification("new-code", null, RecoveryCode, "recovery"),
                default
            );
        Equal(1, facts.RecoveryConsumptions);
        Equal(1, facts.Replacements);
        Equal(8L, facts.Epoch);
        Equal(8L, facts.Session!.AuthorizationEpoch);
        Equal(200L, facts.Factor!.LastAcceptedStep);
        Equal(10, result.RecoveryCodes!.Count);
        Equal(true, result.Status.Verified);
        Equal<DateTimeOffset?>(Now.AddHours(2), result.Status.ExpiresAt);
        Equal<Guid?>(null, facts.Session.ChallengeId);
        Equal<string?>(null, facts.Session.ChallengeKind);
        Equal<DateTimeOffset?>(null, facts.Session.ChallengeExpiresAt);
        Equal<DateTimeOffset?>(null, facts.Session.PasswordVerifiedAt);
        Equal<string?>(null, facts.Session.PendingProtectedSecret);
        Equal(1, facts.Failures.Count);
        Equal("identity.mfa.rotate", facts.Audits.Single().Action);
        Equal("totp", facts.Audits.Single().SafeDetails["method"]);
        Equal(
            true,
            facts.Events.IndexOf("match:new-factor")
                < facts.Events.IndexOf("consume-recovery")
        );
        Equal(
            true,
            facts.Events.IndexOf("advance-epoch")
                < facts.Events.IndexOf("write-session")
        );
        Equal(1, facts.Commits);
    }

    private static async Task SuccessfulEnrollment()
    {
        var facts = new InMemoryAdminMfa();
        var start = await facts
            .Service()
            .StartAsync(new("Enroll", "password", UserId), default);
        var input = new AdminMfaVerifyInput(
            start.ChallengeId,
            "new-code",
            "totp",
            null,
            null,
            UserId
        );
        var result = await facts.Service().VerifyAsync(input, default);
        Equal(8L, facts.Epoch);
        Equal(10, result.RecoveryCodes!.Count);
        Equal<DateTimeOffset?>(Now.AddHours(8), result.Status.ExpiresAt);
        Equal("identity.mfa.enroll", facts.Audits.Single().Action);
        await UseCaseErrorAsync(409, "identity.mfa_challenge_expired", () =>
            facts.Service().VerifyAsync(input, default)
        );
        Equal(1, facts.Replacements);
        Equal(2, facts.Commits);
    }

    private static async Task TotpReplay()
    {
        var facts = new InMemoryAdminMfa();
        facts.SetChallenge();
        var result = await facts
            .Service()
            .VerifyAsync(facts.Verification(), default);
        Equal<IReadOnlyList<string>?>(null, result.RecoveryCodes);
        Equal(7L, facts.Epoch);
        Equal(100L, facts.Factor!.LastAcceptedStep);
        facts.SetChallenge();
        await UseCaseErrorAsync(403, "identity.mfa_invalid_credential", () =>
            facts.Service().VerifyAsync(facts.Verification(), default)
        );
        Equal("99,100", string.Join(',', facts.PreviouslyAcceptedSteps));
        Equal(100L, facts.Factor.LastAcceptedStep);
        Equal(1, facts.Failures.Count);
        Equal(2, facts.Commits);
    }

    private static async Task RecoveryReplay()
    {
        var facts = new InMemoryAdminMfa();
        facts.SetChallenge();
        facts.Failures.Add(Now.AddMinutes(-1));
        var result = await facts
            .Service()
            .VerifyAsync(facts.Verification(RecoveryCode, "recovery"), default);
        Equal(true, result.Status.Verified);
        Equal(false, facts.RecoveryCodes.Contains(RecoveryCode));
        Equal(1, facts.Failures.Count);
        Equal("recovery", facts.Audits.Single().SafeDetails["method"]);
        facts.SetChallenge();
        await UseCaseErrorAsync(403, "identity.mfa_invalid_credential", () =>
            facts
                .Service()
                .VerifyAsync(
                    facts.Verification(RecoveryCode, "recovery"),
                    default
                )
        );
        Equal(0, facts.PreviouslyAcceptedSteps.Count);
        Equal(2, facts.Failures.Count);
        Equal(2, facts.Commits);
    }

    private static Task ProofBoundaries() =>
        Sync(() =>
        {
            var facts = new InMemoryAdminMfa();
            facts.SetChallenge();
            var session = facts.Session! with
            {
                ProofIssuedAt = Now.AddHours(-1),
                ProofExpiresAt = Now.AddHours(1),
                StepUpAt = Now,
            };
            Equal(
                true,
                AdminMfaPolicy
                    .Describe(true, session, facts.Identity!, facts.Epoch, Now)
                    .Verified
            );
            foreach (
                var invalid in new[]
                {
                    session with
                    {
                        ProofIssuedAt = Now.AddTicks(1),
                    },
                    session with
                    {
                        ProofExpiresAt = Now,
                    },
                    session with
                    {
                        ProofExpiresAt = Now.AddHours(8).AddTicks(1),
                    },
                    session with
                    {
                        ProofIssuedAt = null,
                    },
                    session with
                    {
                        AuthorizationEpoch = 6,
                    },
                }
            )
            {
                var status = AdminMfaPolicy.Describe(
                    true,
                    invalid,
                    facts.Identity!,
                    facts.Epoch,
                    Now
                );
                Equal(false, status.Verified);
                Equal<DateTimeOffset?>(null, status.ExpiresAt);
                Equal(false, status.StepUp);
            }
            var shorterTicket = facts.Identity! with
            {
                ExpiresAt = Now.AddMinutes(30),
            };
            Equal(
                false,
                AdminMfaPolicy
                    .Describe(true, session, shorterTicket, facts.Epoch, Now)
                    .Verified
            );
            Equal(
                false,
                AdminMfaPolicy
                    .Describe(
                        true,
                        session with
                        {
                            StepUpAt = Now.AddMinutes(-5),
                        },
                        facts.Identity!,
                        facts.Epoch,
                        Now
                    )
                    .StepUp
            );
            Equal(
                false,
                AdminMfaPolicy
                    .Describe(
                        true,
                        session with
                        {
                            StepUpAt = Now.AddTicks(1),
                        },
                        facts.Identity!,
                        facts.Epoch,
                        Now
                    )
                    .StepUp
            );
            Equal(
                true,
                AdminMfaPolicy
                    .Describe(
                        true,
                        session with
                        {
                            StepUpAt = Now.AddMinutes(-5).AddTicks(1),
                        },
                        facts.Identity!,
                        facts.Epoch,
                        Now
                    )
                    .StepUp
            );
        });

    private static async Task ReadStatus()
    {
        var facts = new InMemoryAdminMfa();
        var status = await facts.Service().StatusAsync(default);
        Equal(false, status.Enrolled);
        Equal(false, status.Verified);
        Equal(0, facts.Saves);
        Equal(1, facts.Commits);
    }

    private static async Task WorkspaceAuthority()
    {
        var facts = new InMemoryAdminMfa();
        var status = await facts.Service().RequireWorkspaceAsync(true, default);
        Equal(true, status.Verified);
        Equal(true, status.StepUp);
        Equal(0, facts.Saves);
        Equal(1, facts.Commits);
        Equal(
            true,
            facts.Events.IndexOf("begin")
                < facts.Events.IndexOf("require-authority-transaction")
        );
        var expired = new InMemoryAdminMfa();
        expired.Proof = expired.Proof with { StepUpAt = Now.AddMinutes(-5) };
        await UseCaseErrorAsync(403, "identity.step_up_required", () =>
            expired.Service().RequireWorkspaceAsync(true, default)
        );
        Equal(0, expired.Commits);
    }

    private static async Task RevokeSession()
    {
        var absent = new InMemoryAdminMfa { Identity = null };
        await absent.Service().RevokeCurrentAsync(default);
        Equal(0, absent.Begun);
        var differentOwner = new InMemoryAdminMfa();
        differentOwner.SetChallenge();
        differentOwner.Session = differentOwner.Session! with
        {
            UserId = Guid.NewGuid(),
        };
        await differentOwner.Service().RevokeCurrentAsync(default);
        Equal(0, differentOwner.Saves);
        Equal(1, differentOwner.Commits);
        Equal<DateTimeOffset?>(null, differentOwner.Session.RevokedAt);

        var facts = new InMemoryAdminMfa();
        facts.SetChallenge("Rotate");
        facts.Session = facts.Session! with
        {
            ProofIssuedAt = Now,
            ProofExpiresAt = Now.AddHours(1),
            StepUpAt = Now,
        };
        await facts.Service().RevokeCurrentAsync(default);
        Equal<DateTimeOffset?>(Now, facts.Session!.RevokedAt);
        Equal<Guid?>(null, facts.Session.ChallengeId);
        Equal<string?>(null, facts.Session.PendingProtectedSecret);
        Equal<DateTimeOffset?>(null, facts.Session.PasswordVerifiedAt);
        Equal<DateTimeOffset?>(null, facts.Session.ProofIssuedAt);
        Equal<DateTimeOffset?>(null, facts.Session.ProofExpiresAt);
        Equal<DateTimeOffset?>(null, facts.Session.StepUpAt);
        Equal(1, facts.Saves);
        Equal(1, facts.Commits);
    }
}
