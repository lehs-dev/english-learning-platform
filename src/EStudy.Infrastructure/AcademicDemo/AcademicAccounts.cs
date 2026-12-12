using System.Net.Mail;
using EStudy.Application.Common;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicAccounts(StudyDbContext db, UserManager<IdentityUser<Guid>> users,
    RoleManager<IdentityRole<Guid>> roles, SignInManager<IdentityUser<Guid>> signIn, TimeProvider clock,
    IConfiguration configuration, EStudy.Application.Identity.IIdentityAccess identity)
{
    public sealed record Registration(string? Name, string? Email, string? Password, string? ConfirmPassword);
    public sealed record Credentials(string? Email, string? Password, string? Portal, bool RememberMe = false);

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
            LockoutEnabled = true
        };
        try
        {
            await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
            await RegistrationAccess.RequireLearnerRoleAsync(db, roles, ct);
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                if (RegistrationAccess.IsDuplicateIdentity(created))
                    return;
                if (created.Errors.Any(e => e.Code.StartsWith("Password", StringComparison.Ordinal)))
                    throw InvalidPassword();
                if (created.Errors.Any(e => e.Code is "InvalidEmail" or "InvalidUserName"))
                    throw InvalidEmail();
                throw new InvalidOperationException("Academic registration failed unexpectedly.");
            }
            if (!(await users.AddToRoleAsync(user, "Learner")).Succeeded)
                throw new InvalidOperationException("Learner role assignment failed.");
            db.AccountStates.Add(AccountState.NewLearner(user.Id, name, clock.GetUtcNow()));
            db.Set<AcademicLearner>().Add(AcademicStudy.NewLearner(user.Id, name, false));
            db.Set<GovernanceAuditLog>().Add(new(user.Id, "academic.account.register", "Account", user.Id, clock.GetUtcNow(),
                Guid.NewGuid(), new { accountKind = "Learner", activationState = "Active" }));
            await AuthorizationEpochs.AdvanceAsync(db, [user.Id], ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (RegistrationAccess.IsDuplicateIdentity(ex))
        {
            db.ChangeTracker.Clear();
        }
    }

    private static (string Name, string Email, string Password) ValidateRegistration(Registration input)
    {
        var name = input.Name?.Trim();
        var email = input.Email?.Trim().ToLowerInvariant();
        if (name is not { Length: >= 2 and <= 40 } || name.Any(char.IsControl))
            throw new UseCaseException(400, "academic.invalid_display_name", "Tên hiển thị phải có từ 2 đến 40 ký tự và không chứa ký tự điều khiển.");
        if (email is not { Length: > 0 and <= 254 } || email.Any(char.IsControl) ||
            !MailAddress.TryCreate(email, out var address) || address.Address != email || address.User.Length > 64 ||
            !address.Host.Contains('.') || Uri.CheckHostName(address.Host) != UriHostNameType.Dns)
            throw InvalidEmail();
        if (input.Password is not { Length: >= 8 and <= 128 } password)
            throw InvalidPassword();
        if (!string.Equals(input.ConfirmPassword, password, StringComparison.Ordinal))
            throw new UseCaseException(400, "academic.password_mismatch", "Mật khẩu xác nhận chưa khớp.");
        return (name, email, password);
    }

    public async Task LoginAsync(Credentials input, CancellationToken ct)
    {
        if (input.Email is not { Length: > 0 and <= 254 } || input.Password is not { Length: > 0 and <= 128 })
            throw InvalidLogin();
        var identifier = input.Email.Trim();
        var usernameLogin = input.Portal != "admin" && identifier.Length == 34 &&
            identifier.StartsWith("t_", StringComparison.Ordinal) && !identifier.Contains('@');
        var user = usernameLogin ? await users.FindByNameAsync(identifier) : await users.FindByEmailAsync(identifier);
        await SignInAsync(user, input.Password, input.Portal == "admin", ct, rememberMe: input.RememberMe,
            teacherOnly: usernameLogin);
    }

    public async Task LoginTrialAsync(CancellationToken ct)
    {
        if (configuration["AcademicDemo:LearnerPassword"] is not { Length: > 0 } password)
            throw InvalidLogin();
        await SignInAsync(await users.FindByIdAsync(AcademicBootstrap.Demo.ToString()), password, false, ct, trial: true);
    }

    private async Task SignInAsync(IdentityUser<Guid>? user, string password, bool admin, CancellationToken ct,
        bool trial = false, bool rememberMe = false, bool teacherOnly = false)
    {
        if (user is null)
            throw InvalidLogin();
        var state = await db.AccountStates.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        if (state is null || state.IsSuspended || state.ActivationState != "Active" ||
            admin != (state.AccountKind == "Admin") || (trial && state.AccountKind != "Learner") ||
            (teacherOnly && state.AccountKind != "Teacher"))
            throw InvalidLogin();
        if (!(await signIn.PasswordSignInAsync(user, password, isPersistent: rememberMe, lockoutOnFailure: true)).Succeeded)
            throw InvalidLogin();
    }

    public async Task<object> AccountAsync(Guid id, CancellationToken ct)
    {
        return await (from user in db.Users.AsNoTracking()
                      join state in db.AccountStates.AsNoTracking() on user.Id equals state.UserId
                      where user.Id == id
                      select new
                      {
                          id,
                          user.Email,
                          name = state.DisplayName,
                          kind = state.AccountKind,
                          state.ActivationState,
                          state.IsSuspended,
                          joinedAt = state.ActivatedAt
                      })
            .SingleOrDefaultAsync(ct) ?? throw InvalidLogin();
    }

    public sealed record DisplayNameInput(string Name);

    public async Task RenameAsync(Guid id, DisplayNameInput input, CancellationToken ct)
    {
        var name = input.Name?.Trim();
        if (name is not { Length: >= 2 and <= 40 } || name.Any(char.IsControl))
            throw AcademicStudy.Invalid("Tên hiển thị phải có từ 2 đến 40 ký tự.");
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        if (await identity.GetActorAsync(id, ct) is not { AccountKind: "Teacher" or "Admin" })
            throw InvalidLogin();
        var state = await db.AccountStates.FindAsync([id], ct) ?? throw InvalidLogin();
        state.ChangeAcademicDisplayName(name, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static UseCaseException InvalidLogin() =>
        new(401, "academic.invalid_credentials", "Thông tin đăng nhập chưa đúng hoặc tài khoản chưa thể đăng nhập.");

    private static UseCaseException InvalidEmail() =>
        new(400, "academic.invalid_email", "Nhập địa chỉ email hợp lệ.");

    private static UseCaseException InvalidPassword() =>
        new(400, "academic.invalid_password", "Mật khẩu phải dài 8–128 ký tự, có chữ hoa, chữ thường, chữ số và ký tự đặc biệt.");
}
