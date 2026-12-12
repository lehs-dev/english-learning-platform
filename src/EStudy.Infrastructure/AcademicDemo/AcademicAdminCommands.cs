using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicAdminCommands(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users,
    IAcademicTeacherDecisions teacherDecisions,
    IIdentityAccess identity,
    TimeProvider clock
)
{
    public async Task SuspendAsync(
        Guid admin,
        Guid id,
        SuspensionInput input,
        CancellationToken ct
    )
    {
        await using var transaction =
            await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var actor = await RequireAccountAdminAsync(admin, ct);
        if (id == admin)
            throw new UseCaseException(
                403,
                "identity.self_management",
                "Bạn không thể tự đổi trạng thái tài khoản."
            );
        var state = await db.AccountStates.FindAsync([id], ct)
            ?? throw AcademicStudy.Missing();
        var user = await users.FindByIdAsync(id.ToString())
            ?? throw AcademicStudy.Missing();
        var now = clock.GetUtcNow();
        if (state.AccountKind == "Admin")
        {
            var targetRoles = await users.GetRolesAsync(user);
            if (
                await ControlledGovernanceBootstrap.IsInitializedAsync(db, ct)
                || targetRoles.Count != 1
                || targetRoles[0] != AcademicBootstrap.AdminRole
                || !(
                    await CurrentIdentityGrants.ReadGovernanceAsync(db, id, ct)
                ).IsSubsetOf(actor.Permissions)
            )
                throw new UseCaseException(
                    403,
                    "academic.admin_status_forbidden",
                    "Chỉ quản lý tài khoản Admin demo trong cùng phạm vi quyền."
                );
            if (
                input.Suspend
                && !await HasOtherActiveDemoAdminAsync(id, now, ct)
            )
                throw new UseCaseException(
                    409,
                    "academic.last_admin",
                    "Cần giữ ít nhất một quản trị viên demo đang hoạt động."
                );
        }
        var prior = state.IsSuspended;
        state.ChangeSuspension(
            admin,
            input.Revision,
            input.Suspend,
            input.Reason,
            now
        );
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded)
            throw AccountChanged();
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    admin,
                    "academic.account.suspension",
                    "Account",
                    id,
                    now,
                    state.Rev,
                    new
                    {
                        suspendedBefore = prior,
                        suspendedAfter = state.IsSuspended,
                        reason = input.Reason.Trim(),
                    }
                )
            );
        await AuthorizationEpochs.AdvanceAsync(db, [id], ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private Task<bool> HasOtherActiveDemoAdminAsync(
        Guid id,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        (
            from state in db.AccountStates.AsNoTracking()
            join user in db.Users.AsNoTracking() on state.UserId equals user.Id
            join membership in db.UserRoles on user.Id equals membership.UserId
            join role in db.Roles on membership.RoleId equals role.Id
            where
                user.Id != id
                && state.AccountKind == "Admin"
                && state.ActivationState == "Active"
                && !state.IsSuspended
                && user.EmailConfirmed
                && (
                    !user.LockoutEnabled
                    || user.LockoutEnd == null
                    || user.LockoutEnd <= now
                )
                && role.Name == AcademicBootstrap.AdminRole
                && !db.Set<RoleGovernanceState>()
                    .Any(status =>
                        status.RoleId == role.Id && status.ArchivedAt != null
                    )
            select user.Id
        ).AnyAsync(ct);

    public async Task SetTeacherRoleAsync(
        Guid admin,
        Guid id,
        RoleInput input,
        CancellationToken ct
    )
    {
        if (!input.CanCreateCourses.HasValue || input.Revision == Guid.Empty)
            throw AcademicStudy.Invalid(
                "Chọn cấp hoặc thu quyền trên phiên bản tài khoản hiện tại."
            );
        await using var transaction =
            await GovernanceSecurityTransaction.BeginAsync(db, ct);
        await RequireAccountAdminAsync(admin, ct);
        var state = await db.AccountStates.SingleOrDefaultAsync(
            x => x.UserId == id,
            ct
        );
        if (
            state
            is not {
                AccountKind: "Teacher",
                ActivationState: "Active",
                IsSuspended: false
            }
        )
            throw AcademicStudy.Missing();
        if (state.Rev != input.Revision)
            throw AccountChanged();
        var user = await users.FindByIdAsync(id.ToString())
            ?? throw AcademicStudy.Missing();
        var role = await db.Set<TeacherDecisionReceipt>()
            .AnyAsync(row => row.TeacherId == id, ct)
            ? TeacherPartnershipStore.TeacherRole
            : AcademicBootstrap.CreatorRole;
        var exists = await users.IsInRoleAsync(user, role);
        if (exists == input.CanCreateCourses)
            return;
        var result = exists
            ? await users.RemoveFromRoleAsync(user, role)
            : await users.AddToRoleAsync(user, role);
        if (
            !result.Succeeded
            || !(await users.UpdateSecurityStampAsync(user)).Succeeded
        )
            throw AccountChanged();
        var now = clock.GetUtcNow();
        state.RecordAcademicAccountChange(now);
        await AuthorizationEpochs.AdvanceAsync(db, [id], ct);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    admin,
                    "academic.teacher.authoring",
                    "Account",
                    id,
                    now,
                    state.Rev,
                    new
                    {
                        role,
                        grantedBefore = exists,
                        grantedAfter = input.CanCreateCourses.Value,
                    }
                )
            );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<Actor> RequireAccountAdminAsync(
        Guid id,
        CancellationToken ct
    )
    {
        var actor = await identity.GetActorAsync(id, ct);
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

    public async Task DecideAsync(
        Guid admin,
        Guid id,
        DecisionInput input,
        CancellationToken ct
    )
    {
        var reason = input.Approve ? null : input.Reason?.Trim();
        var requestId = input.RequestId ?? input.Revision;
        if (input.Revision == Guid.Empty || requestId == Guid.Empty)
            throw AcademicStudy.Invalid(
                "Thiếu phiên bản hồ sơ hoặc mã yêu cầu."
            );
        if (!input.Approve && reason is not { Length: >= 1 and <= 1000 })
            throw AcademicStudy.Invalid(
                "Lý do từ chối phải có từ 1 đến 1.000 ký tự."
            );
        await teacherDecisions.DecideAcademicAsync(
            id,
            new(admin, input.Revision, requestId, reason),
            input.Approve,
            ct
        );
    }

    public async Task PublishAnnouncementAsync(
        Guid admin,
        AnnouncementInput input,
        CancellationToken ct
    )
    {
        var announcement = input.Announcement?.Trim();
        if (announcement is null || announcement.Length > 400)
            throw AcademicStudy.Invalid("Thông báo tối đa 400 ký tự.");
        await using var transaction =
            await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var site = await db.Set<AcademicSite>().FindAsync([1], ct)
            ?? throw AcademicStudy.Missing();
        if (site.Announcement == announcement)
            return;
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    admin,
                    "academic.site.announcement",
                    "AcademicSite",
                    Guid.Empty,
                    clock.GetUtcNow(),
                    Guid.NewGuid(),
                    new { before = site.Announcement, after = announcement }
                )
            );
        site.Announcement = announcement;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static UseCaseException AccountChanged() =>
        new(
            409,
            "academic.account_changed",
            "Tài khoản đã thay đổi. Hãy tải lại và thử lại."
        );
}
