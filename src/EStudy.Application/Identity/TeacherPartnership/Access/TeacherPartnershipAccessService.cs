using EStudy.Application.Common;

namespace EStudy.Application.Identity.TeacherPartnership;

public sealed class TeacherPartnershipAccessService(
    ITeacherPartnershipIdentity credentials,
    ITeacherPartnershipAccounts accounts,
    IIdentityAccess identity,
    TimeProvider clock
)
{
    public async Task<MfaSessionIdentity> RequireLearnerAsync(
        CancellationToken ct
    )
    {
        var ticket = await credentials.ReadSessionAsync(ct)
            ?? throw TeacherPartnershipErrors.Denied();
        var user = await credentials.LoadCredentialsAsync(ticket.UserId, ct);
        if (
            user is null
            || !user.EmailConfirmed
            || !user.HasPassword
            || user.SecurityStamp != ticket.Stamp
            || await credentials.IsLockedOutAsync(user.Id, ct)
            || await accounts.ReadAccessAsync(user.Id, ct)
                is not {
                    AccountKind: "Learner",
                    ActivationState: "Active",
                    IsSuspended: false
                }
            || (await credentials.ReadGrantsAsync(user.Id, ct)).Contains(
                Permissions.AdminAccess
            )
        )
            throw TeacherPartnershipErrors.Denied();
        return ticket;
    }

    public async Task RequireReviewTargetAsync(
        Guid actorId,
        Guid learnerId,
        CancellationToken ct
    )
    {
        if (
            learnerId == actorId
            || (await accounts.FindLearnerLinkAsync(learnerId, ct))?.TeacherId
                == actorId
            || await accounts.ReadAccessAsync(learnerId, ct)
                is not {
                    AccountKind: "Learner",
                    ActivationState: "Active",
                    IsSuspended: false
                }
            || (await credentials.ReadGrantsAsync(learnerId, ct)).Contains(
                Permissions.AdminAccess
            )
        )
            throw TeacherPartnershipErrors.Missing();
    }

    public async Task<bool> IsActiveTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        await accounts.ReadAccessAsync(teacherId, ct)
            is {
                AccountKind: "Teacher",
                ActivationState: "Active",
                IsSuspended: false
            }
        && await accounts.FindTeacherLinkAsync(teacherId, ct) is not null
        && !(await credentials.ReadGrantsAsync(teacherId, ct)).Contains(
            Permissions.AdminAccess
        );

    public async Task<Actor> RequirePortalDecisionActorAsync(
        Guid expectedId,
        CancellationToken ct
    )
    {
        var ticket = await credentials.ReadSessionAsync(ct)
            ?? throw TeacherPartnershipErrors.Denied();
        TeacherPartnershipErrors.ExpectAccount(ticket.UserId, expectedId);
        var user = await credentials.ReadCredentialsAsync(ticket.UserId, ct);
        var actor = await identity.GetActorAsync(ticket.UserId, ct);
        if (
            user?.SecurityStamp != ticket.Stamp
            || actor?.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.TeacherApplicationReview)
        )
            throw new UseCaseException(
                403,
                "academic.application_forbidden",
                "Bạn không có quyền xét hồ sơ giảng viên."
            );
        return actor;
    }

    public async Task<Actor> RequirePortalReissueActorAsync(
        Guid expectedId,
        CancellationToken ct
    )
    {
        var ticket = await credentials.ReadSessionAsync(ct)
            ?? throw TeacherPartnershipErrors.Denied();
        TeacherPartnershipErrors.ExpectAccount(ticket.UserId, expectedId);
        var user = await credentials.ReadCredentialsAsync(ticket.UserId, ct);
        var actor = await identity.GetActorAsync(ticket.UserId, ct);
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || user?.SecurityStamp != ticket.Stamp
            || actor?.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.TeacherApplicationReview)
            || !actor.Has(Permissions.AssignRoles)
        )
            throw TeacherPartnershipErrors.Denied();
        return actor;
    }
}
