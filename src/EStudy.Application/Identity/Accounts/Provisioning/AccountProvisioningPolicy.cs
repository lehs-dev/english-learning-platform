using EStudy.Application.Common;
using EStudy.Application.SelfStudy;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity.Accounts.Provisioning;

public static class AccountProvisioningPolicy
{
    public static string RoleForKind(string? kind) =>
        kind switch
        {
            "Learner" => "Learner",
            "Teacher" => PortalRoles.CourseCreator,
            "Admin" => PortalRoles.Administrator,
            _ => throw SelfStudyErrors.Invalid(
                "Chọn vai trò Học viên, Giảng viên hoặc Quản trị viên."
            ),
        };

    public static void RequireExpectedActor(Guid currentId, Guid expectedId)
    {
        if (currentId != expectedId)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Tài khoản đã thay đổi. Hãy tải lại."
            );
    }

    public static Actor RequireAdministrator(Actor? actor)
    {
        if (
            actor?.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.AssignRoles)
        )
            throw AccountErrors.Denied();
        return actor;
    }

    public static AccountRoleSnapshot RequireAvailableRole(
        AccountRoleSnapshot? role
    ) => role is { IsArchived: false } ? role : throw AccountErrors.Denied();

    public static void RequireTeacherLink(TeacherLearnerLinkSnapshot candidate)
    {
        if (
            candidate.Account
                is not {
                    AccountKind: "Learner",
                    ActivationState: "Active",
                    IsSuspended: false
                }
            || candidate.HasTeacherLink
            || candidate.Applications.Any(status =>
                status
                    is TeacherApplicationStatus.Pending
                        or TeacherApplicationStatus.Approved
            )
        )
            throw AccountErrors.LearnerLinkUnavailable();
    }

    public static void RequireGrantableAdministratorRole(
        Actor actor,
        AccountRoleSnapshot role
    )
    {
        if (
            role.Permissions.Any(permission => !actor.Has(permission))
            || role.HasGovernedGrants
        )
            throw AccountErrors.Denied();
    }

    public static string UnlockReason(string? reason)
    {
        reason = reason?.Trim();
        return reason is { Length: >= 1 and <= 1000 }
            ? reason
            : throw SelfStudyErrors.Invalid("Nhập lý do từ 1 đến 1.000 ký tự.");
    }

    public static void RequireUnlockable(
        AccountAccessSnapshot state,
        Guid expectedRevision
    )
    {
        if (state.Revision != expectedRevision)
            throw AccountErrors.Changed();
        if (state.IsSuspended || state.ActivationState != "Active")
            throw new UseCaseException(
                409,
                "academic.account_inactive",
                "Tài khoản chưa ở trạng thái có thể đăng nhập."
            );
    }
}
