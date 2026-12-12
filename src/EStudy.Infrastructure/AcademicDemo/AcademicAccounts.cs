using System.Net.Mail;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicAccounts(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users,
    RoleManager<IdentityRole<Guid>> roles,
    SignInManager<IdentityUser<Guid>> signIn,
    TimeProvider clock,
    IConfiguration configuration,
    EStudy.Application.Identity.IIdentityAccess identity
)
{
    public async Task RegisterAsync(Registration input, CancellationToken ct)
    {
        var (name, email, password) = ValidateRegistration(input);
        var id = Guid.NewGuid();
        var user = new IdentityUser<Guid>
        {
            Id = id,
            UserName = $"l_{id:N}",
            Email = email,
            EmailConfirmed = true,
            LockoutEnabled = true,
        };
        try
        {
            await using var tx = await GovernanceSecurityTransaction.BeginAsync(
                db,
                ct
            );
            await RegistrationAccess.RequireLearnerRoleAsync(db, roles, ct);
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                if (RegistrationAccess.IsDuplicateIdentity(created))
                    return;
                if (
                    created.Errors.Any(e =>
                        e.Code.StartsWith("Password", StringComparison.Ordinal)
                    )
                )
                    throw InvalidPassword();
                if (
                    created.Errors.Any(e =>
                        e.Code is "InvalidEmail" or "InvalidUserName"
                    )
                )
                    throw InvalidEmail();
                throw new InvalidOperationException(
                    "Academic registration failed unexpectedly."
                );
            }
            if (!(await users.AddToRoleAsync(user, "Learner")).Succeeded)
                throw new InvalidOperationException(
                    "Learner role assignment failed."
                );
            db.AccountStates.Add(
                AccountState.NewLearner(user.Id, name, clock.GetUtcNow())
            );
            db.Set<AcademicLearner>()
                .Add(StudyProfiles.NewLearner(user.Id, name, false));
            db.Set<GovernanceAuditLog>()
                .Add(
                    new(
                        user.Id,
                        "academic.account.register",
                        "Account",
                        user.Id,
                        clock.GetUtcNow(),
                        Guid.NewGuid(),
                        new
                        {
                            accountKind = "Learner",
                            activationState = "Active",
                        }
                    )
                );
            await AuthorizationEpochs.AdvanceAsync(db, [user.Id], ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex)
            when (RegistrationAccess.IsDuplicateIdentity(ex))
        {
            db.ChangeTracker.Clear();
        }
    }

    private static (
        string Name,
        string Email,
        string Password
    ) ValidateRegistration(Registration input)
    {
        var name = input.Name?.Trim();
        var email = input.Email?.Trim().ToLowerInvariant();
        if (name is not { Length: >= 2 and <= 40 } || name.Any(char.IsControl))
            throw new UseCaseException(
                400,
                "academic.invalid_display_name",
                "Tên hiển thị phải có từ 2 đến 40 ký tự và không chứa ký tự điều khiển."
            );
        if (
            email is not { Length: > 0 and <= 254 }
            || email.Any(char.IsControl)
            || !MailAddress.TryCreate(email, out var address)
            || address.Address != email
            || address.User.Length > 64
            || !address.Host.Contains('.')
            || Uri.CheckHostName(address.Host) != UriHostNameType.Dns
        )
            throw InvalidEmail();
        if (input.Password is not { Length: >= 8 and <= 128 } password)
            throw InvalidPassword();
        if (
            !string.Equals(
                input.ConfirmPassword,
                password,
                StringComparison.Ordinal
            )
        )
            throw new UseCaseException(
                400,
                "academic.password_mismatch",
                "Mật khẩu xác nhận chưa khớp."
            );
        return (name, email, password);
    }

    public async Task LoginAsync(Credentials input, CancellationToken ct)
    {
        if (
            input.Email is not { Length: > 0 and <= 254 }
            || input.Password is not { Length: > 0 and <= 128 }
        )
            throw InvalidLogin();
        var identifier = input.Email.Trim();
        var usernameLogin =
            input.Portal != "admin"
            && identifier.Length == 34
            && identifier.StartsWith("t_", StringComparison.Ordinal)
            && !identifier.Contains('@');
        var user = usernameLogin
            ? await users.FindByNameAsync(identifier)
            : await users.FindByEmailAsync(identifier);
        await SignInAsync(
            user,
            input.Password,
            input.Portal == "admin",
            ct,
            rememberMe: input.RememberMe,
            teacherOnly: usernameLogin
        );
    }

    public async Task LoginTrialAsync(CancellationToken ct)
    {
        if (
            configuration["AcademicDemo:LearnerPassword"]
            is not { Length: > 0 } password
        )
            throw InvalidLogin();
        await SignInAsync(
            await users.FindByIdAsync(AcademicBootstrap.Demo.ToString()),
            password,
            false,
            ct,
            trial: true
        );
    }

    private async Task SignInAsync(
        IdentityUser<Guid>? user,
        string password,
        bool admin,
        CancellationToken ct,
        bool trial = false,
        bool rememberMe = false,
        bool teacherOnly = false
    )
    {
        if (user is null)
            throw InvalidLogin();
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        if (
            state is null
            || state.IsSuspended
            || state.ActivationState != "Active"
            || admin != (state.AccountKind == "Admin")
            || (trial && state.AccountKind != "Learner")
            || (teacherOnly && state.AccountKind != "Teacher")
        )
            throw InvalidLogin();
        if (
            !(
                await signIn.PasswordSignInAsync(
                    user,
                    password,
                    isPersistent: rememberMe,
                    lockoutOnFailure: true
                )
            ).Succeeded
        )
            throw InvalidLogin();
    }

    public async Task<object> AccountAsync(Guid id, CancellationToken ct)
    {
        return await (
            from user in db.Users.AsNoTracking()
            join state in db.AccountStates.AsNoTracking()
                on user.Id equals state.UserId
            where user.Id == id
            select new
            {
                id,
                user.Email,
                name = state.DisplayName,
                kind = state.AccountKind,
                state.ActivationState,
                state.IsSuspended,
                joinedAt = state.ActivatedAt,
            }
        ).SingleOrDefaultAsync(ct) ?? throw InvalidLogin();
    }

    public async Task RenameAsync(
        Guid id,
        DisplayNameInput input,
        CancellationToken ct
    )
    {
        var name = input.Name?.Trim();
        if (name is not { Length: >= 2 and <= 40 } || name.Any(char.IsControl))
            throw AcademicStudy.Invalid(
                "Tên hiển thị phải có từ 2 đến 40 ký tự."
            );
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        if (
            await identity.GetActorAsync(id, ct)
            is not { AccountKind: "Teacher" or "Admin" }
        )
            throw InvalidLogin();
        var state = await db.AccountStates.FindAsync([id], ct)
            ?? throw InvalidLogin();
        state.ChangeAcademicDisplayName(name, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static UseCaseException InvalidLogin() =>
        new(
            401,
            "academic.invalid_credentials",
            "Thông tin đăng nhập chưa đúng hoặc tài khoản chưa thể đăng nhập."
        );

    private static UseCaseException InvalidEmail() =>
        new(400, "academic.invalid_email", "Nhập địa chỉ email hợp lệ.");

    private static UseCaseException InvalidPassword() =>
        new(
            400,
            "academic.invalid_password",
            "Mật khẩu phải dài 8–128 ký tự, có chữ hoa, chữ thường, chữ số và ký tự đặc biệt."
        );

    public async Task<object> AdminCreateAsync(
        Guid currentId,
        AdminAccountInput input,
        CancellationToken ct
    )
    {
        var (name, email, password) = ValidateRegistration(
            new(input.Name, input.Email, input.Password, input.ConfirmPassword)
        );
        var kind = input.Kind;
        var roleName = kind switch
        {
            "Learner" => "Learner",
            "Teacher" => AcademicBootstrap.CreatorRole,
            "Admin" => AcademicBootstrap.AdminRole,
            _ => throw AcademicStudy.Invalid(
                "Chọn vai trò Học viên, Giảng viên hoặc Quản trị viên."
            ),
        };
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await RequireAccountAdminAsync(
            currentId,
            input.ExpectedAccountId,
            ct
        );
        var role = await roles.FindByNameAsync(roleName) ?? throw Denied();
        if (
            await db.Set<RoleGovernanceState>()
                .AnyAsync(
                    state =>
                        state.RoleId == role.Id && state.ArchivedAt != null,
                    ct
                )
        )
            throw Denied();
        if (kind == "Learner")
            await RegistrationAccess.RequireLearnerRoleAsync(db, roles, ct);
        if (
            kind == "Teacher"
            && (
                !input.LinkedLearnerId.HasValue
                || !await db.AccountStates.AnyAsync(
                    state =>
                        state.UserId == input.LinkedLearnerId
                        && state.AccountKind == "Learner"
                        && state.ActivationState == "Active"
                        && !state.IsSuspended,
                    ct
                )
                || await db.Set<TeacherAccountLink>()
                    .AnyAsync(
                        link => link.LearnerId == input.LinkedLearnerId,
                        ct
                    )
                || await db.Set<TeacherApplication>()
                    .AnyAsync(
                        application =>
                            application.ApplicantLearnerId
                                == input.LinkedLearnerId
                            && (
                                application.Status
                                    == TeacherApplicationStatus.Pending
                                || application.Status
                                    == TeacherApplicationStatus.Approved
                            ),
                        ct
                    )
            )
        )
            throw new UseCaseException(
                409,
                "academic.learner_link_unavailable",
                "Chọn học viên đang hoạt động, chưa liên kết và chưa có hồ sơ ứng tuyển đang xử lý."
            );
        if (kind == "Admin")
        {
            var grants = await roles.GetClaimsAsync(role);
            if (
                grants.Any(claim =>
                    claim.Type == "permission" && !actor.Has(claim.Value)
                )
                || await db.Set<GovernedRoleGrant>()
                    .AnyAsync(grant => grant.RoleId == role.Id, ct)
            )
                throw Denied();
        }
        var id = Guid.NewGuid();
        var user = new IdentityUser<Guid>
        {
            Id = id,
            UserName = kind == "Teacher" ? "t_" + id.ToString("N") : email,
            Email = email,
            EmailConfirmed = true,
            LockoutEnabled = true,
        };
        try
        {
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                if (RegistrationAccess.IsDuplicateIdentity(created))
                    throw DuplicateAccount();
                if (
                    created.Errors.Any(error =>
                        error.Code.StartsWith(
                            "Password",
                            StringComparison.Ordinal
                        )
                    )
                )
                    throw InvalidPassword();
                throw new InvalidOperationException(
                    "Academic account could not be created."
                );
            }
            if (!(await users.AddToRoleAsync(user, roleName)).Succeeded)
                throw new InvalidOperationException(
                    "Academic account could not be assigned its role."
                );
            var now = clock.GetUtcNow();
            db.AccountStates.Add(
                kind == "Learner"
                    ? AccountState.NewLearner(id, name, now)
                    : AccountState.NewAcademicStaff(id, name, kind!, now)
            );
            if (kind == "Learner")
                db.Set<AcademicLearner>()
                    .Add(StudyProfiles.NewLearner(id, name, false));
            if (kind == "Teacher")
                db.Set<TeacherAccountLink>()
                    .Add(new(input.LinkedLearnerId!.Value, id, now));
            await AuthorizationEpochs.AdvanceAsync(db, [id], ct);
            db.Set<GovernanceAuditLog>()
                .Add(
                    new(
                        actor.Id,
                        "academic.account.create",
                        "Account",
                        id,
                        now,
                        Guid.NewGuid(),
                        new
                        {
                            accountKind = kind,
                            role = roleName,
                            status = "Active",
                        }
                    )
                );
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException error)
            when (RegistrationAccess.IsDuplicateIdentity(error))
        {
            throw DuplicateAccount();
        }
        return new { id, kind };
    }

    public async Task UnlockAsync(
        Guid currentId,
        Guid id,
        UnlockInput input,
        CancellationToken ct
    )
    {
        var reason = input.Reason?.Trim();
        if (reason is not { Length: >= 1 and <= 1000 })
            throw AcademicStudy.Invalid("Nhập lý do từ 1 đến 1.000 ký tự.");
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await RequireAccountAdminAsync(
            currentId,
            input.ExpectedAccountId,
            ct
        );
        var state = await db.AccountStates.SingleOrDefaultAsync(
            row => row.UserId == id,
            ct
        ) ?? throw AcademicStudy.Missing();
        if (state.Rev != input.Revision)
            throw new UseCaseException(
                409,
                "academic.account_changed",
                "Tài khoản đã thay đổi. Hãy tải lại."
            );
        if (state.IsSuspended || state.ActivationState != "Active")
            throw new UseCaseException(
                409,
                "academic.account_inactive",
                "Tài khoản chưa ở trạng thái có thể đăng nhập."
            );
        var user = await users.FindByIdAsync(id.ToString())
            ?? throw AcademicStudy.Missing();
        var now = clock.GetUtcNow();
        var wasLocked = user.LockoutEnd > now;
        var attempts = user.AccessFailedCount;
        if (!wasLocked && attempts == 0)
            return;
        if (
            !(await users.ResetAccessFailedCountAsync(user)).Succeeded
            || !(await users.SetLockoutEndDateAsync(user, null)).Succeeded
        )
            throw new UseCaseException(
                409,
                "academic.account_changed",
                "Tài khoản đã thay đổi. Hãy tải lại."
            );
        state.RecordAcademicAccountChange(now);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor.Id,
                    "academic.account.unlock",
                    "Account",
                    id,
                    now,
                    state.Rev,
                    new
                    {
                        reason,
                        lockedBefore = wasLocked,
                        lockedAfter = false,
                        failedAttemptsBefore = attempts,
                        failedAttemptsAfter = 0,
                    }
                )
            );
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task<Actor> RequireAccountAdminAsync(
        Guid currentId,
        Guid expectedId,
        CancellationToken ct
    )
    {
        if (currentId != expectedId)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Tài khoản đã thay đổi. Hãy tải lại."
            );
        var actor = await identity.GetActorAsync(currentId, ct);
        if (
            actor?.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.AssignRoles)
        )
            throw Denied();
        return actor;
    }

    private static UseCaseException Denied() =>
        new(
            403,
            "academic.account_admin_forbidden",
            "Bạn không có quyền quản trị tài khoản."
        );

    private static UseCaseException DuplicateAccount() =>
        new(
            409,
            "academic.duplicate_account",
            "Email đã thuộc một tài khoản demo."
        );
}
