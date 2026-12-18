using EStudy.Application.Common;
using EStudy.Application.Engagement.Planning;
using EStudy.Domain.Identity.Profiles;

namespace EStudy.Application.Identity.Profiles;

public sealed class AccountService(
    IPlatformSession session,
    IProfileStore store,
    IPlatformCredentials credentials,
    StudyCalendar calendar,
    TimeProvider clock,
    IAdminInvitations? admins = null,
    IWorkspaceStore? spaces = null
)
{
    public Task<AccountProfile> RegisterAsync(
        string email,
        string password,
        string handle,
        string displayName,
        CancellationToken ct
    ) => CreateAsync(false, email, password, handle, displayName, ct);

    // Only the explicit local bootstrap command can reach this operation from the host.
    public Task<AccountProfile> BootstrapAdminAsync(
        string email,
        string password,
        string handle,
        string displayName,
        CancellationToken ct
    ) => CreateAsync(true, email, password, handle, displayName, ct);

    private async Task<AccountProfile> CreateAsync(
        bool admin,
        string email,
        string password,
        string handle,
        string displayName,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        if (admin)
        {
            await session.LockAsync("platform:bootstrap", ct);
            if (await store.HasAdminAsync(ct))
                throw new UseCaseException(
                    409,
                    "admin.exists",
                    "An administrator already exists."
                );
        }
        var id = Guid.NewGuid();
        var now = clock.GetUtcNow().UtcDateTime;
        var profile = admin
            ? AccountProfile.ProvisionAdmin(id, handle, displayName, now)
            : AccountProfile.Register(id, handle, displayName, now);
        await credentials.CreateAsync(id, email, password, ct, admin);
        store.Add(profile);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return profile;
    }

    public async Task<PlatformTicket> SignInAsync(
        string email,
        string password,
        CancellationToken ct
    )
    {
        var ticket = await credentials.AuthenticateAsync(email, password, ct)
            ?? throw InvalidLogin();
        await ResolveAsync(ticket, ct);
        return ticket;
    }

    public async Task<AccountProfile> ResolveAsync(
        PlatformTicket ticket,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"learner:{ticket.UserId:D}", ct);
        var account = await ActiveAsync(ticket.UserId, ct);
        if (!await credentials.IsCurrentAsync(ticket, ct))
            throw InvalidLogin();
        await session.RequireAsync(
            account.UserId,
            account.AccountKind switch
            {
                "Admin" => "admin.access",
                "Teacher" => "class.manage.own",
                "Learner" => "study.learn",
                _ => throw InvalidLogin(),
            },
            ct
        );
        await tx.CommitAsync(ct);
        return account;
    }

    public async Task<AccountProfile> EditAsync(
        Guid actor,
        string displayName,
        string? avatarUrl,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"learner:{actor:D}", ct);
        var account = await ActiveAsync(actor, ct);
        await session.RequireAsync(
            actor,
            account.AccountKind switch
            {
                "Admin" => "admin.access",
                "Teacher" => "class.manage.own",
                "Learner" => "study.learn",
                _ => throw InvalidLogin(),
            },
            ct
        );
        PlatformConcurrency.Check(account.Stamp, stamp);
        account.Edit(displayName, avatarUrl);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return account;
    }

    public async Task<AccountProfile> ChangeStateAsync(
        Guid admin,
        Guid target,
        string next,
        string reason,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        if (admins != null)
            await session.LockAsync("platform:groups", ct);
        await session.LockAsync($"learner:{target:D}", ct);
        await session.RequireAsync(admin, "admin.access", ct);
        var account = await store.AccountAsync(target, ct)
            ?? throw new UseCaseException(
                404,
                "account.missing",
                "Account not found."
            );
        PlatformConcurrency.Check(account.Stamp, stamp);
        var old = account.State;
        account.ChangeState(admin, next, reason);
        store.Add(
            AuditEvent.Record(
                admin,
                "account.state",
                "Account",
                target.ToString("D"),
                reason,
                clock.GetUtcNow().UtcDateTime,
                old,
                next
            )
        );
        await session.SaveAsync(ct);
        if (
            admins != null
            && account.AccountKind == "Admin"
            && !await admins.HasManagerAsync(ct)
        )
            throw new UseCaseException(
                409,
                "admin.last_manager",
                "Keep an active manager."
            );
        await tx.CommitAsync(ct);
        return account;
    }

    public async Task<LearnerProfile> SetPreferencesAsync(
        Guid actor,
        LearnerPreferences settings,
        byte[]? stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"learner:{actor:D}", ct);
        await session.RequireAsync(actor, "study.learn", ct);
        var learner = await store.LearnerAsync(actor, ct);
        PlatformConcurrency.Check(learner?.Stamp, stamp);
        var now = clock.GetUtcNow().UtcDateTime;
        if (learner is null)
        {
            learner = LearnerProfile.Onboard(actor, settings, now);
            store.Add(learner);
        }
        else
        {
            if (learner.TimeZoneId != settings.TimeZoneId)
                await calendar.CurrentAsync(actor, now, ct);
            learner.Change(settings);
        }
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return learner;
    }

    public async Task<TeacherProfile> ApplyAsync(
        Guid actor,
        string education,
        string? bio,
        byte[]? stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"learner:{actor:D}", ct);
        await session.RequireAsync(actor, "teacher.apply", ct);
        var teacher = await store.TeacherAsync(actor, ct);
        PlatformConcurrency.Check(teacher?.Stamp, stamp);
        if (teacher is null)
        {
            teacher = TeacherProfile.Apply(actor, education, bio);
            store.Add(teacher);
        }
        else
            teacher.Resubmit(education, bio);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return teacher;
    }

    public async Task<AccountProfile> DecideAsync(
        Guid admin,
        Guid target,
        string decision,
        string? reason,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.LockAsync($"learner:{target:D}", ct);
        await session.RequireAsync(admin, "teacher.manage", ct);
        var account = await ActiveAsync(target, ct);
        var teacher = await store.TeacherAsync(target, ct)
            ?? throw new UseCaseException(
                404,
                "teacher.missing",
                "Application not found."
            );
        PlatformConcurrency.Check(teacher.Stamp, stamp);
        var promotion = teacher.State == "Pending";
        var dual = spaces != null && await spaces.HasOptedInAsync(target, ct);
        if (
            account.AccountKind != (promotion ? "Learner" : "Teacher")
            && !(dual && account.AccountKind == "Learner")
        )
            throw new UseCaseException(
                409,
                "teacher.invalid_role",
                "Account role changed."
            );
        teacher.Decide(admin, decision, reason, clock.GetUtcNow().UtcDateTime);
        await session.SaveAsync(ct);
        // SQL changes the account, membership, security stamp and audit atomically.
        var result = await ActiveAsync(target, ct);
        if (dual && decision == "Suspended" && result.AccountKind == "Teacher")
        {
            await spaces!.ChangeAsync(target, "Learner", result.Stamp, ct);
            result = await ActiveAsync(target, ct);
        }
        if (
            promotion
            && decision == "Active"
            && result.AccountKind != "Teacher"
        )
            throw new UseCaseException(
                409,
                "teacher.promotion_failed",
                "The account role was not updated."
            );
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<IReadOnlyList<TeacherProfile>> PendingAsync(
        Guid admin,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(admin, "teacher.manage", ct);
        var pending = await store.PendingAsync(ct);
        await tx.CommitAsync(ct);
        return pending;
    }

    public async Task<LearnerProfile?> PreferencesAsync(
        Guid actor,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(actor, "study.learn", ct);
        var profile = await store.LearnerAsync(actor, ct);
        await tx.CommitAsync(ct);
        return profile;
    }

    public async Task<TeacherProfile> ApplicationAsync(
        Guid actor,
        Guid target,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var permission =
            actor != target ? "teacher.manage"
            : (await ActiveAsync(actor, ct)).AccountKind == "Teacher"
                ? "class.manage.own"
            : "teacher.apply";
        await session.RequireAsync(actor, permission, ct);
        var application = await store.TeacherAsync(target, ct)
            ?? throw new UseCaseException(
                404,
                "teacher.missing",
                "Application not found."
            );
        await tx.CommitAsync(ct);
        return application;
    }

    public async Task<IReadOnlyList<AuditEvent>> AuditAsync(
        Guid admin,
        string target,
        string key,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(admin, "audit.read", ct);
        var result = await store.EventsAsync(target, key, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    private static UseCaseException InvalidLogin() =>
        new(401, "account.invalid_login", "Sign in again.");

    private async Task<AccountProfile> ActiveAsync(
        Guid user,
        CancellationToken ct
    ) =>
        await store.AccountAsync(user, ct) is { State: "Active" } account
            ? account
            : throw InvalidLogin();
}
