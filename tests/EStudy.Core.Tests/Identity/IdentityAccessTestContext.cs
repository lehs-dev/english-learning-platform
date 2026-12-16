using EStudy.Application.Identity;
using EStudy.Application.Identity.Access;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class IdentityAccessTestContext
{
    internal static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        12,
        0,
        0,
        TimeSpan.Zero
    );
    internal Guid LearnerId { get; } = Guid.NewGuid();
    internal Guid TeacherId { get; } = Guid.NewGuid();
    internal InMemoryIdentityAccess Store { get; } = new();
    internal LearnerRegistrationService Registration { get; }
    internal PasswordResetService PasswordReset { get; }
    internal TeacherRecoverySetupService TeacherRecovery { get; }
    internal IdentityAccessService Access { get; }

    internal IdentityAccessTestContext()
    {
        var clock = new TestClock(Now);
        var teachers = new TeacherCredentialAccess(Store);
        Registration = new(Store, Store, Store, Store, Store, Store, clock);
        PasswordReset = new(Store, Store, teachers, Store, Store, Store);
        TeacherRecovery = new(
            Store,
            Store,
            teachers,
            Store,
            Store,
            Store,
            clock
        );
        Access = new(Store, Store, teachers);
        Store.Credentials.Add(
            LearnerId,
            new(LearnerId, "learner@example.com", true, true, "learner-stamp")
        );
        Store.Credentials.Add(
            TeacherId,
            new(TeacherId, null, false, true, "teacher-stamp")
        );
        Store.Accounts.Add(
            LearnerId,
            new("Learner", "Active", Now.AddDays(-1), false)
        );
        Store.Accounts.Add(
            TeacherId,
            new("Teacher", "Active", Now.AddDays(-1), false)
        );
        Store.Passwords.Add(LearnerId, "LearnerPassword1!");
        Store.Passwords.Add(TeacherId, "TeacherPassword1!");
        Store.TeacherLinks.Add(TeacherId);
        Store.Session = new(
            TeacherId,
            Guid.NewGuid(),
            "teacher-stamp",
            Now.AddHours(1)
        );
    }

    internal void VerifyTeacherEmail() =>
        Store.Credentials[TeacherId] = Store.Credentials[TeacherId] with
        {
            Email = "teacher@example.com",
            EmailConfirmed = true,
        };
}
