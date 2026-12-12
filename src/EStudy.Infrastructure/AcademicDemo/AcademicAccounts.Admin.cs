using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicAccounts
{
    public sealed record AdminAccountInput(Guid ExpectedAccountId, string? Kind, string? Name,
        string? Email, string? Password, string? ConfirmPassword, Guid? LinkedLearnerId);
    public sealed record UnlockInput(Guid ExpectedAccountId, Guid Revision, string? Reason);

    public async Task<object> AdminCreateAsync(Guid currentId, AdminAccountInput input, CancellationToken ct)
    {
        var (name, email, password) = ValidateRegistration(new(input.Name, input.Email, input.Password, input.ConfirmPassword));
        var kind = input.Kind;
        var roleName = kind switch
        {
            "Learner" => "Learner",
            "Teacher" => AcademicBootstrap.CreatorRole,
            "Admin" => AcademicBootstrap.AdminRole,
            _ => throw AcademicStudy.Invalid("Chọn vai trò Học viên, Giảng viên hoặc Quản trị viên.")
        };
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var actor = await RequireAccountAdminAsync(currentId, input.ExpectedAccountId, ct);
        var role = await roles.FindByNameAsync(roleName) ?? throw Denied();
        if (await db.Set<RoleGovernanceState>().AnyAsync(state => state.RoleId == role.Id && state.ArchivedAt != null, ct))
            throw Denied();
        if (kind == "Learner")
            await RegistrationAccess.RequireLearnerRoleAsync(db, roles, ct);
        if (kind == "Teacher" && (!input.LinkedLearnerId.HasValue ||
            !await db.AccountStates.AnyAsync(state => state.UserId == input.LinkedLearnerId && state.AccountKind == "Learner" &&
                state.ActivationState == "Active" && !state.IsSuspended, ct) ||
            await db.Set<TeacherAccountLink>().AnyAsync(link => link.LearnerId == input.LinkedLearnerId, ct) ||
            await db.Set<TeacherApplication>().AnyAsync(application => application.ApplicantLearnerId == input.LinkedLearnerId &&
                (application.Status == TeacherApplicationStatus.Pending || application.Status == TeacherApplicationStatus.Approved), ct)))
            throw new UseCaseException(409, "academic.learner_link_unavailable",
                "Chọn học viên đang hoạt động, chưa liên kết và chưa có hồ sơ ứng tuyển đang xử lý.");
        if (kind == "Admin")
        {
            var grants = await roles.GetClaimsAsync(role);
            if (grants.Any(claim => claim.Type == "permission" && !actor.Has(claim.Value)) ||
                await db.Set<GovernedRoleGrant>().AnyAsync(grant => grant.RoleId == role.Id, ct))
                throw Denied();
        }
        var id = Guid.NewGuid();
        var user = new IdentityUser<Guid>
        {
            Id = id,
            UserName = kind == "Teacher" ? "t_" + id.ToString("N") : email,
            Email = email,
            EmailConfirmed = true,
            LockoutEnabled = true
        };
        try
        {
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                if (RegistrationAccess.IsDuplicateIdentity(created))
                    throw DuplicateAccount();
                if (created.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal)))
                    throw InvalidPassword();
                throw new InvalidOperationException("Academic account could not be created.");
            }
            if (!(await users.AddToRoleAsync(user, roleName)).Succeeded)
                throw new InvalidOperationException("Academic account could not be assigned its role.");
            var now = clock.GetUtcNow();
            db.AccountStates.Add(kind == "Learner" ? AccountState.NewLearner(id, name, now) :
                AccountState.NewAcademicStaff(id, name, kind!, now));
            if (kind == "Learner")
                db.Set<AcademicLearner>().Add(AcademicStudy.NewLearner(id, name, false));
            if (kind == "Teacher")
                db.Set<TeacherAccountLink>().Add(new(input.LinkedLearnerId!.Value, id, now));
            await AuthorizationEpochs.AdvanceAsync(db, [id], ct);
            db.Set<GovernanceAuditLog>().Add(new(actor.Id, "academic.account.create", "Account", id, now, Guid.NewGuid(),
                new { accountKind = kind, role = roleName, status = "Active" }));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException error) when (RegistrationAccess.IsDuplicateIdentity(error)) { throw DuplicateAccount(); }
        return new { id, kind };
    }

    public async Task UnlockAsync(Guid currentId, Guid id, UnlockInput input, CancellationToken ct)
    {
        var reason = input.Reason?.Trim();
        if (reason is not { Length: >= 1 and <= 1000 })
            throw AcademicStudy.Invalid("Nhập lý do từ 1 đến 1.000 ký tự.");
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var actor = await RequireAccountAdminAsync(currentId, input.ExpectedAccountId, ct);
        var state = await db.AccountStates.SingleOrDefaultAsync(row => row.UserId == id, ct) ?? throw AcademicStudy.Missing();
        if (state.Rev != input.Revision)
            throw new UseCaseException(409, "academic.account_changed", "Tài khoản đã thay đổi. Hãy tải lại.");
        if (state.IsSuspended || state.ActivationState != "Active")
            throw new UseCaseException(409, "academic.account_inactive", "Tài khoản chưa ở trạng thái có thể đăng nhập.");
        var user = await users.FindByIdAsync(id.ToString()) ?? throw AcademicStudy.Missing();
        var now = clock.GetUtcNow();
        var wasLocked = user.LockoutEnd > now;
        var attempts = user.AccessFailedCount;
        if (!wasLocked && attempts == 0)
            return;
        if (!(await users.ResetAccessFailedCountAsync(user)).Succeeded ||
            !(await users.SetLockoutEndDateAsync(user, null)).Succeeded)
            throw new UseCaseException(409, "academic.account_changed", "Tài khoản đã thay đổi. Hãy tải lại.");
        state.RecordAcademicAccountChange(now);
        db.Set<GovernanceAuditLog>().Add(new(actor.Id, "academic.account.unlock", "Account", id, now, state.Rev,
            new
            {
                reason,
                lockedBefore = wasLocked,
                lockedAfter = false,
                failedAttemptsBefore = attempts,
                failedAttemptsAfter = 0
            }));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task<Actor> RequireAccountAdminAsync(Guid currentId, Guid expectedId, CancellationToken ct)
    {
        if (currentId != expectedId)
            throw new UseCaseException(409, "identity.account_changed", "Tài khoản đã thay đổi. Hãy tải lại.");
        var actor = await identity.GetActorAsync(currentId, ct);
        if (actor?.AccountKind != "Admin" || !actor.Has(Permissions.AdminAccess) || !actor.Has(Permissions.AssignRoles))
            throw Denied();
        return actor;
    }

    private static UseCaseException Denied() => new(403, "academic.account_admin_forbidden", "Bạn không có quyền quản trị tài khoản.");
    private static UseCaseException DuplicateAccount() => new(409, "academic.duplicate_account", "Email đã thuộc một tài khoản demo.");
}
