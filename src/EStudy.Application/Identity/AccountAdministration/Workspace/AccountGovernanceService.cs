using EStudy.Application.Common;
using EStudy.Application.SelfStudy;

namespace EStudy.Application.Identity.Administration;

public sealed class AccountGovernanceService(
    IAccountAdministrationStore accounts,
    IIdentityAccess identity,
    TimeProvider clock
) : IAccountGovernance
{
    public async Task SuspendAsync(
        Guid administratorId,
        Guid accountId,
        ChangeAccountSuspensionRequest request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await accounts.BeginAsync(
            cancellationToken
        );
        var administrator = await RequireAdministratorAsync(
            administratorId,
            cancellationToken
        );
        if (accountId == administratorId)
            throw new UseCaseException(
                403,
                "identity.self_management",
                "Bạn không thể tự đổi trạng thái tài khoản."
            );

        var account = await accounts.GetAsync(accountId, cancellationToken);
        var now = clock.GetUtcNow();
        if (account.AccountKind == "Admin")
        {
            var scope = await accounts.GetAdministratorScopeAsync(
                accountId,
                cancellationToken
            );
            if (
                scope.ControlledProvisioning
                || scope.Roles.Count != 1
                || scope.Roles[0] != PortalRoles.Administrator
                || !scope.Permissions.IsSubsetOf(administrator.Permissions)
            )
                throw new UseCaseException(
                    403,
                    "academic.admin_status_forbidden",
                    "Chỉ quản lý tài khoản Admin demo trong cùng phạm vi quyền."
                );
            if (
                request.Suspend
                && !await accounts.HasOtherActiveAdministratorAsync(
                    accountId,
                    now,
                    cancellationToken
                )
            )
                throw new UseCaseException(
                    409,
                    "academic.last_admin",
                    "Cần giữ ít nhất một quản trị viên demo đang hoạt động."
                );
        }
        AccountSuspensionPolicy.Validate(
            administratorId,
            accountId,
            account.Revision,
            request.Revision,
            account.IsSuspended,
            request.Suspend,
            request.Reason
        );
        await accounts.SaveSuspensionAsync(
            administratorId,
            accountId,
            request,
            now,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SetTeacherRoleAsync(
        Guid administratorId,
        Guid accountId,
        ChangeCourseCreationPermissionRequest request,
        CancellationToken cancellationToken
    )
    {
        if (
            !request.CanCreateCourses.HasValue
            || request.Revision == Guid.Empty
        )
            throw SelfStudyErrors.Invalid(
                "Chọn cấp hoặc thu quyền trên phiên bản tài khoản hiện tại."
            );
        await using var transaction = await accounts.BeginAsync(
            cancellationToken
        );
        await RequireAdministratorAsync(administratorId, cancellationToken);
        var account = await accounts.GetAsync(accountId, cancellationToken);
        if (
            account
            is not {
                AccountKind: "Teacher",
                ActivationState: "Active",
                IsSuspended: false
            }
        )
            throw SelfStudyErrors.Missing();
        if (account.Revision != request.Revision)
            throw AccountAdministrationErrors.Changed();
        var role = await accounts.HasTeacherPartnershipAsync(
            accountId,
            cancellationToken
        )
            ? PortalRoles.PartnerTeacher
            : PortalRoles.CourseCreator;
        var granted = await accounts.IsInRoleAsync(
            accountId,
            role,
            cancellationToken
        );
        if (granted == request.CanCreateCourses)
            return;
        await accounts.SaveAuthoringRoleAsync(
            administratorId,
            accountId,
            role,
            granted,
            request.CanCreateCourses.Value,
            clock.GetUtcNow(),
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Actor> RequireAdministratorAsync(
        Guid accountId,
        CancellationToken cancellationToken
    )
    {
        var actor = await identity.GetActorAsync(accountId, cancellationToken);
        if (
            actor?.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.AssignRoles)
        )
            throw new UseCaseException(
                403,
                "academic.account_admin_forbidden",
                "Bạn không có quyền quản trị tài khoản."
            );
        return actor;
    }
}
