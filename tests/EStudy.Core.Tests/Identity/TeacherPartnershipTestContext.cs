using EStudy.Application.Identity;
using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Identity;

namespace EStudy.Core.Tests.Identity;

internal sealed class TeacherPartnershipTestContext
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
    internal Guid AdministratorId { get; } = Guid.NewGuid();
    internal Guid LearnerId { get; } = Guid.NewGuid();
    internal Guid TeacherId { get; } = Guid.NewGuid();
    internal Guid ApplicationId { get; } = Guid.NewGuid();
    internal Guid GrantId { get; } = Guid.NewGuid();
    internal InMemoryTeacherPartnership Store { get; }
    internal TestIdentity Identity { get; }
    internal TeacherPartnershipAccessService Access { get; }
    internal TeacherPartnershipRoleService Roles { get; }
    internal TeacherApplicationDecisionService Decisions { get; }
    internal TeacherActivationService Activation { get; }
    internal TeacherPartnershipAccountService Accounts { get; }

    internal TeacherPartnershipTestContext(
        bool provisioned = true,
        string name = "Teacher Applicant"
    )
    {
        Store = new(AdministratorId, Now);
        Identity = new(
            new(AdministratorId, Store.Governance.ActorGrants, "Admin")
        );
        var clock = new TestClock(Now);
        var authority = new AccountGovernanceAuthority(Store, Store, clock);
        Access = new(Store, Store, Identity, clock);
        Roles = new(Store, Store.Governance, Store, clock);
        Decisions = new(
            Store,
            Store,
            Store,
            Store,
            Access,
            Roles,
            authority,
            clock
        );
        Activation = new(
            Store,
            Store,
            Store,
            Store,
            Store,
            Access,
            authority,
            clock
        );
        Accounts = new(Store, Store, Store, Store, Access, clock);
        Store.Credentials.Add(
            AdministratorId,
            new(AdministratorId, "admin", true, true, "administrator-stamp")
        );
        Store.Credentials.Add(
            LearnerId,
            new(LearnerId, "learner", true, true, "learner-stamp")
        );
        Store.Passwords.Add(LearnerId, "LearnerPassword1!");
        Store.Accounts.Add(
            LearnerId,
            new(LearnerId, "Learner", "Active", false, Guid.NewGuid())
        );
        var form = new TeacherApplicationForm(
            name,
            "Biography",
            "Experience",
            "Motivation",
            "Qualifications"
        );
        var application = EStudy.Domain.Identity.TeacherApplication.Submit(
            ApplicationId,
            LearnerId,
            form,
            Guid.NewGuid(),
            Now.AddDays(-1)
        );
        Store.Applications.Add(ApplicationId, application);
        if (provisioned)
        {
            var expected = application.Rev;
            application.Approve(
                AdministratorId,
                expected,
                Guid.NewGuid(),
                Now.AddHours(-1)
            );
            Store.Receipts.Add(
                ApplicationId,
                new(
                    ApplicationId,
                    Guid.NewGuid(),
                    expected,
                    application.Rev,
                    AdministratorId,
                    TeacherId
                )
            );
            Store.Credentials.Add(
                TeacherId,
                new(
                    TeacherId,
                    $"t_{TeacherId:N}",
                    false,
                    false,
                    "teacher-stamp"
                )
            );
            Store.Accounts.Add(
                TeacherId,
                new(
                    TeacherId,
                    "Teacher",
                    "PendingActivation",
                    false,
                    Guid.NewGuid()
                )
            );
            Store.Links.Add(
                LearnerId,
                new(LearnerId, TeacherId, Now.AddHours(-1))
            );
            Store.Grants.Add(
                GrantId,
                TeacherActivationGrantSnapshot.Create(
                    GrantId,
                    LearnerId,
                    TeacherId,
                    AdministratorId,
                    Now.AddHours(-1),
                    null
                )
            );
        }
        UseSession(LearnerId);
    }

    internal void UseSession(Guid userId) =>
        Store.Session = new(
            userId,
            Guid.NewGuid(),
            Store.Credentials[userId].SecurityStamp!,
            Now.AddHours(1)
        );

    internal TeacherActivationInput ActivationInput() =>
        new(
            LearnerId,
            GrantId,
            Guid.NewGuid(),
            "LearnerPassword1!",
            "TeacherPassword1!",
            "TeacherPassword1!"
        );

    internal TeacherDecisionInput DecisionInput() =>
        new(
            AdministratorId,
            Store.Applications[ApplicationId].Rev,
            Guid.NewGuid(),
            null
        );

    internal TeacherReissueInput ReissueInput() =>
        new(
            AdministratorId,
            Store.Accounts[TeacherId].Revision,
            Guid.NewGuid(),
            "Replace the expired invitation"
        );
}
