using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.AcademicDemo;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class TeacherPartnershipStore(
    StudyDbContext db,
    MfaSessionContext session,
    GovernanceAuthority authority,
    UserManager<IdentityUser<Guid>> users,
    SignInManager<IdentityUser<Guid>> signIn,
    TimeProvider clock,
    IIdentityAccess identity
) : ITeacherPartnershipStore, IAcademicTeacherDecisions
{
    internal const string TeacherRole = "TeacherAuthoring";

    public async Task<TeacherDecisionReceiptView> DecideAsync(
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            approve
                ? Permissions.TeacherApplicationApprove
                : Permissions.TeacherApplicationReview,
            false,
            true,
            ct
        );
        Expect(actor.UserId, input.ExpectedAccountId);
        if (!actor.Scopes.Contains(UserManagementScope.AllLearners))
            throw Missing();
        var receipt = await DecideUnderLockAsync(
            actor.UserId,
            applicationId,
            input,
            approve,
            false,
            ct
        );
        await tx.CommitAsync(ct);
        return receipt;
    }

    public async Task DecideAcademicAsync(
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var ticket = await session.ReadAsync() ?? throw Denied();
        Expect(ticket.UserId, input.ExpectedAccountId);
        var user = await db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ticket.UserId, ct);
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
        try
        {
            await DecideUnderLockAsync(
                actor.Id,
                applicationId,
                input,
                approve,
                true,
                ct
            );
            await tx.CommitAsync(ct);
        }
        catch (UseCaseException ex) when (ex.Status == 409)
        {
            throw new UseCaseException(
                409,
                ex.Code,
                "Hồ sơ hoặc tài khoản đã thay đổi. Hãy tải lại và thử lại."
            );
        }
    }

    private async Task<TeacherDecisionReceiptView> DecideUnderLockAsync(
        Guid actorId,
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        bool recoverLegacyApproval,
        CancellationToken ct
    )
    {
        var learnerId = await db.Set<TeacherApplication>()
            .AsNoTracking()
            .Where(x => x.Id == applicationId)
            .Select(x => (Guid?)x.ApplicantLearnerId)
            .SingleOrDefaultAsync(ct)
            ?? throw Missing();
        await TeacherApplicationStore.AcquireAsync(db, learnerId, ct);
        await RequireReviewTargetAsync(actorId, learnerId, ct);
        var application = await db.Set<TeacherApplication>()
            .SingleAsync(x => x.Id == applicationId, ct);
        var existing = await db.Set<TeacherDecisionReceipt>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.ApplicationId == applicationId, ct);
        if (existing is not null)
        {
            if (
                existing.RequestId != input.RequestId
                || existing.ExpectedRevision != input.ExpectedRevision
                || existing.ActorId != actorId
                || (existing.TeacherId.HasValue != approve)
                || application.DecisionReason != input.Reason
            )
                throw Conflict();
            return Receipt(application, existing.TeacherId);
        }
        if (
            await db.Set<TeacherDecisionReceipt>()
                .AnyAsync(x => x.RequestId == input.RequestId, ct)
        )
            throw Conflict();
        var legacyApproval =
            recoverLegacyApproval
            && approve
            && application.Status == TeacherApplicationStatus.Approved;
        if (
            (
                !legacyApproval
                && application.Status != TeacherApplicationStatus.Pending
            )
            || application.Rev != input.ExpectedRevision
            || await db.Set<TeacherApplication>()
                .AnyAsync(x => x.PreviousApplicationId == applicationId, ct)
        )
            throw Conflict();
        var now = clock.GetUtcNow();
        var revision = Guid.NewGuid();
        Guid? teacherId = null;
        try
        {
            if (approve)
            {
                if (
                    await db.Set<TeacherAccountLink>()
                        .AnyAsync(x => x.LearnerId == learnerId, ct)
                )
                    throw Conflict();
                if (legacyApproval)
                    application.RecordProvisioning(
                        input.ExpectedRevision,
                        revision
                    );
                else
                    application.Approve(
                        actorId,
                        input.ExpectedRevision,
                        revision,
                        now
                    );
                var role = await TeacherRoleAsync(actorId, ct);
                teacherId = Guid.NewGuid();
                var username = "t_" + Guid.NewGuid().ToString("N");
                db.Users.Add(
                    new IdentityUser<Guid>
                    {
                        Id = teacherId.Value,
                        UserName = username,
                        NormalizedUserName = users.NormalizeName(username),
                        SecurityStamp = Guid.NewGuid().ToString("N"),
                        ConcurrencyStamp = Guid.NewGuid().ToString("D"),
                        LockoutEnabled = true,
                        EmailConfirmed = false,
                    }
                );
                var teacher = AccountState.NewTeacher(teacherId.Value, now);
                if (recoverLegacyApproval)
                {
                    var name = application.Form.FullName;
                    if (name.Length > 40)
                        name = name[
                            ..(char.IsHighSurrogate(name[39]) ? 39 : 40)
                        ];
                    teacher.ChangeAcademicDisplayName(name, now);
                }
                db.AccountStates.Add(teacher);
                db.Set<TeacherAccountLink>()
                    .Add(new(learnerId, teacherId.Value, now));
                db.UserRoles.Add(
                    new IdentityUserRole<Guid>
                    {
                        UserId = teacherId.Value,
                        RoleId = role.Id,
                    }
                );
                await AuthorizationEpochs.AdvanceAsync(
                    db,
                    [teacherId.Value],
                    ct
                );
                db.Set<TeacherActivationGrant>()
                    .Add(
                        new(
                            Guid.NewGuid(),
                            learnerId,
                            teacherId.Value,
                            actorId,
                            now,
                            null
                        )
                    );
            }
            else
                application.Reject(
                    actorId,
                    input.ExpectedRevision,
                    revision,
                    input.Reason,
                    now
                );
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(409, ex.Code, ex.Message);
        }
        db.Set<TeacherDecisionReceipt>()
            .Add(
                new(
                    applicationId,
                    input.RequestId,
                    input.ExpectedRevision,
                    revision,
                    actorId,
                    teacherId
                )
            );
        db.Set<TeacherPartnershipNotice>()
            .Add(
                new(
                    learnerId,
                    applicationId,
                    approve ? "Approved" : "Rejected",
                    now
                )
            );
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    legacyApproval ? "teachers.application.provision_approved"
                        : approve ? "teachers.application.approve"
                        : "teachers.application.reject",
                    "TeacherApplication",
                    applicationId,
                    now,
                    input.RequestId,
                    new
                    {
                        expectedRevision = input.ExpectedRevision,
                        revision,
                        teacherId,
                        reason = input.Reason,
                    }
                )
            );
        await SaveAsync(ct);
        return Receipt(application, teacherId);
    }

    public async Task<TeacherPartnershipView> ReadAsync(CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var (ticket, _) = await RequireLearnerAsync(ct);
        var link = await db.Set<TeacherAccountLink>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.LearnerId == ticket.UserId, ct);
        TeacherActivationView? teacher = null;
        TeacherGrantView? grant = null;
        if (link is not null)
        {
            var account = await db
                .AccountStates.AsNoTracking()
                .SingleAsync(x => x.UserId == link.TeacherId, ct);
            var username = await db
                .Users.Where(x => x.Id == link.TeacherId)
                .Select(x => x.UserName)
                .SingleAsync(ct);
            teacher = new(link.TeacherId, username!, account.ActivationState);
            if (
                account.ActivationState == "PendingActivation"
                && !account.IsSuspended
            )
            {
                var now = clock.GetUtcNow();
                var current = await db.Set<TeacherActivationGrant>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.TeacherId == link.TeacherId
                            && x.LearnerId == ticket.UserId
                            && x.ConsumedAt == null
                            && x.RevokedAt == null,
                        ct
                    );
                if (current is not null && current.Available(now))
                    grant = new(current.Id, current.ExpiresAt);
            }
        }
        var notices = await db.Set<TeacherPartnershipNotice>()
            .AsNoTracking()
            .Where(x => x.LearnerId == ticket.UserId)
            .OrderByDescending(x => x.OccurredAt)
            .ThenBy(x => x.Id)
            .Take(20)
            .Select(x => new TeacherNoticeView(x.Id, x.Kind, x.OccurredAt))
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(ticket.UserId, teacher, grant, notices);
    }

    public async Task<TeacherActivationView> ActivateAsync(
        TeacherActivationInput input,
        string password,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var (ticket, learner) = await RequireLearnerAsync(ct);
        Expect(ticket.UserId, input.ExpectedAccountId);
        await TeacherApplicationStore.AcquireAsync(db, ticket.UserId, ct);
        var link = await db.Set<TeacherAccountLink>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.LearnerId == ticket.UserId, ct)
            ?? throw Missing();
        var grant = await db.Set<TeacherActivationGrant>()
            .SingleOrDefaultAsync(
                x =>
                    x.Id == input.GrantId
                    && x.LearnerId == ticket.UserId
                    && x.TeacherId == link.TeacherId,
                ct
            )
            ?? throw Missing();
        var teacher = await db.Users.SingleAsync(
            x => x.Id == link.TeacherId,
            ct
        );
        var state = await db.AccountStates.SingleAsync(
            x => x.UserId == link.TeacherId,
            ct
        );
        if (state.IsSuspended)
            throw Conflict();
        // The original Learner password is verified at the instant of activation:
        // no reusable reauthentication token or cross-account session is issued.
        if (
            users.PasswordHasher.VerifyHashedPassword(
                learner,
                learner.PasswordHash!,
                input.LearnerPassword!
            ) == PasswordVerificationResult.Failed
        )
        {
            var failure = await users.AccessFailedAsync(learner);
            if (!failure.Succeeded)
                throw Conflict();
            await tx.CommitAsync(ct);
            throw new UseCaseException(
                403,
                "identity.reauthentication_failed",
                "Current Learner password is required."
            );
        }
        if (grant.ConsumedAt.HasValue)
        {
            if (
                grant.ConsumedRequestId != input.RequestId
                || state.ActivationState != "Active"
                || teacher.PasswordHash is null
                || users.PasswordHasher.VerifyHashedPassword(
                    teacher,
                    teacher.PasswordHash,
                    password
                ) == PasswordVerificationResult.Failed
            )
                throw Conflict();
            await tx.CommitAsync(ct);
            return new(teacher.Id, teacher.UserName!, state.ActivationState);
        }
        var now = clock.GetUtcNow();
        if (
            !grant.Available(now)
            || state.ActivationState != "PendingActivation"
            || teacher.PasswordHash is not null
        )
            throw Conflict();
        if (
            await db.Set<TeacherActivationGrant>()
                .AnyAsync(x => x.ConsumedRequestId == input.RequestId, ct)
        )
            throw Conflict();
        var activated = await users.AddPasswordAsync(teacher, password);
        if (!activated.Succeeded)
            throw new UseCaseException(
                400,
                "identity.invalid_password",
                "Password does not meet the requirements."
            );
        state.ActivateTeacher(now);
        grant.Consume(input.RequestId, now);
        await AuthorizationEpochs.AdvanceAsync(db, [teacher.Id], ct);
        var applicationId = await ApplicationForTeacherAsync(teacher.Id, ct);
        db.Set<TeacherPartnershipNotice>()
            .Add(new(learner.Id, applicationId, "Activated", now));
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    learner.Id,
                    "teachers.activation.consume",
                    "Account",
                    teacher.Id,
                    now,
                    input.RequestId,
                    new { grantId = grant.Id, revision = state.Rev }
                )
            );
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
        return new(teacher.Id, teacher.UserName!, state.ActivationState);
    }

    public async Task<TeacherGrantView> ReissueAsync(
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.TeacherActivationReissue,
            false,
            true,
            ct
        );
        Expect(actor.UserId, input.ExpectedAccountId);
        if (
            !actor.Scopes.Contains(UserManagementScope.AllTeachers)
            || !actor.Scopes.Contains(UserManagementScope.AllLearners)
        )
            throw Missing();
        var result = await ReissueUnderLockAsync(
            actor.UserId,
            teacherId,
            input,
            ct
        );
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task ReissueAcademicAsync(
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct
    )
    {
        var reason = input.Reason?.Trim();
        if (
            input.RequestId == Guid.Empty
            || input.ExpectedRevision == Guid.Empty
            || reason is not { Length: >= 1 and <= 1000 }
        )
            throw AcademicStudy.Invalid(
                "Cần phiên bản tài khoản và lý do dài từ 1 đến 1.000 ký tự."
            );
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var ticket = await session.ReadAsync() ?? throw Denied();
        Expect(ticket.UserId, input.ExpectedAccountId);
        var currentStamp = await db
            .Users.AsNoTracking()
            .Where(user => user.Id == ticket.UserId)
            .Select(user => user.SecurityStamp)
            .SingleOrDefaultAsync(ct);
        var actor = await identity.GetActorAsync(ticket.UserId, ct);
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || currentStamp != ticket.Stamp
            || actor?.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.TeacherApplicationReview)
            || !actor.Has(Permissions.AssignRoles)
        )
            throw Denied();
        await ReissueUnderLockAsync(
            actor.Id,
            teacherId,
            input with
            {
                Reason = reason,
            },
            ct,
            allowReplay: true
        );
        await tx.CommitAsync(ct);
    }

    private async Task<TeacherGrantView> ReissueUnderLockAsync(
        Guid actorId,
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct,
        bool allowReplay = false
    )
    {
        var link = await db.Set<TeacherAccountLink>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.TeacherId == teacherId, ct)
            ?? throw Missing();
        await TeacherApplicationStore.AcquireAsync(db, link.LearnerId, ct);
        await RequireReviewTargetAsync(actorId, link.LearnerId, ct);
        var recorded = await db.Set<TeacherActivationGrant>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == input.RequestId, ct);
        if (recorded is not null)
        {
            if (
                allowReplay
                && recorded.TeacherId == teacherId
                && recorded.IssuedBy == actorId
                && recorded.Reason == input.Reason
            )
                return new(recorded.Id, recorded.ExpiresAt);
            throw Conflict();
        }
        var state = await db.AccountStates.SingleAsync(
            x => x.UserId == teacherId,
            ct
        );
        if (
            state.Rev != input.ExpectedRevision
            || state.ActivationState != "PendingActivation"
            || state.IsSuspended
            || await db.Users.AnyAsync(
                x => x.Id == teacherId && x.PasswordHash != null,
                ct
            )
        )
            throw Conflict();
        var now = clock.GetUtcNow();
        var previous = await db.Set<TeacherActivationGrant>()
            .SingleOrDefaultAsync(
                x =>
                    x.TeacherId == teacherId
                    && x.ConsumedAt == null
                    && x.RevokedAt == null,
                ct
            );
        previous?.Revoke(now);
        state.RenewTeacherActivation(now);
        // Flush closing old filtered-unique row before inserting replacement;
        // both writes and audit remain in the same transaction.
        await SaveAsync(ct);
        var next = new TeacherActivationGrant(
            input.RequestId,
            link.LearnerId,
            teacherId,
            actorId,
            now,
            input.Reason
        );
        db.Set<TeacherActivationGrant>().Add(next);
        await AuthorizationEpochs.AdvanceAsync(db, [teacherId], ct);
        db.Set<TeacherPartnershipNotice>()
            .Add(
                new(
                    link.LearnerId,
                    await ApplicationForTeacherAsync(teacherId, ct),
                    "Reissued",
                    now
                )
            );
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    "teachers.activation.reissue",
                    "Account",
                    teacherId,
                    now,
                    input.RequestId,
                    new
                    {
                        revision = state.Rev,
                        reason = input.Reason,
                        previousExpiresAt = previous?.ExpiresAt,
                        expiresAt = next.ExpiresAt,
                    }
                )
            );
        await SaveAsync(ct);
        return new(next.Id, next.ExpiresAt);
    }

    public async Task<bool> LoginAsync(
        string username,
        string password,
        CancellationToken ct
    )
    {
        var user = await users.FindByNameAsync(username);
        if (
            user is null
            || user.UserName != username
            || !await IsActiveTeacherAsync(user.Id, ct)
        )
            return false;
        // The specialized SignInManager admits active Teacher usernames without
        // manufacturing an email-confirmed flag. Identity owns password/lockout.
        return (
            await signIn.PasswordSignInAsync(
                user,
                password,
                isPersistent: false,
                lockoutOnFailure: true
            )
        ).Succeeded;
    }

    public async Task<TeacherWorkspaceView> WorkspaceAsync(CancellationToken ct)
    {
        var ticket = await session.ReadAsync() ?? throw Denied();
        if (!await IsActiveTeacherAsync(ticket.UserId, ct))
            throw Denied();
        var user = await db
            .Users.AsNoTracking()
            .SingleAsync(x => x.Id == ticket.UserId, ct);
        if (
            user.SecurityStamp != ticket.Stamp
            || await users.IsLockedOutAsync(user)
        )
            throw Denied();
        return new(
            user.Id,
            user.UserName!,
            await CurrentIdentityGrants.ReadGovernanceAsync(db, user.Id, ct),
            user.EmailConfirmed
        );
    }

    private async Task<bool> IsActiveTeacherAsync(
        Guid id,
        CancellationToken ct
    ) =>
        await db.AccountStates.AnyAsync(
            x =>
                x.UserId == id
                && x.AccountKind == "Teacher"
                && x.ActivationState == "Active"
                && !x.IsSuspended,
            ct
        )
        && await db.Set<TeacherAccountLink>()
            .AnyAsync(x => x.TeacherId == id, ct)
        && !(
            await CurrentIdentityGrants.ReadGovernanceAsync(db, id, ct)
        ).Contains(Permissions.AdminAccess);

    private async Task<(
        MfaSessionIdentity Ticket,
        IdentityUser<Guid> Learner
    )> RequireLearnerAsync(CancellationToken ct)
    {
        var ticket = await session.ReadAsync() ?? throw Denied();
        var user = await db.Users.SingleOrDefaultAsync(
            x => x.Id == ticket.UserId,
            ct
        );
        if (
            user is null
            || !user.EmailConfirmed
            || user.PasswordHash is null
            || user.SecurityStamp != ticket.Stamp
            || await users.IsLockedOutAsync(user)
            || !await db.AccountStates.AnyAsync(
                x =>
                    x.UserId == ticket.UserId
                    && x.AccountKind == "Learner"
                    && x.ActivationState == "Active"
                    && !x.IsSuspended,
                ct
            )
            || (
                await CurrentIdentityGrants.ReadGovernanceAsync(
                    db,
                    ticket.UserId,
                    ct
                )
            ).Contains(Permissions.AdminAccess)
        )
            throw Denied();
        return (ticket, user);
    }

    private async Task RequireReviewTargetAsync(
        Guid actorId,
        Guid learnerId,
        CancellationToken ct
    )
    {
        if (
            learnerId == actorId
            || await db.Set<TeacherAccountLink>()
                .AnyAsync(
                    x => x.LearnerId == learnerId && x.TeacherId == actorId,
                    ct
                )
            || !await db.AccountStates.AnyAsync(
                x =>
                    x.UserId == learnerId
                    && x.AccountKind == "Learner"
                    && x.ActivationState == "Active"
                    && !x.IsSuspended,
                ct
            )
            || (
                await CurrentIdentityGrants.ReadGovernanceAsync(
                    db,
                    learnerId,
                    ct
                )
            ).Contains(Permissions.AdminAccess)
        )
            throw Missing();
    }

    private async Task<IdentityRole<Guid>> TeacherRoleAsync(
        Guid grantedBy,
        CancellationToken ct
    )
    {
        var normalized = users.NormalizeName(TeacherRole);
        var role = await db.Roles.SingleOrDefaultAsync(
            x => x.NormalizedName == normalized,
            ct
        );
        if (role is null)
        {
            role = new(TeacherRole)
            {
                Id = Guid.NewGuid(),
                NormalizedName = normalized,
                ConcurrencyStamp = Guid.NewGuid().ToString("D"),
            };
            db.Roles.Add(role);
            db.Set<RoleGovernanceState>().Add(new(role.Id));
            db.RoleClaims.Add(
                new IdentityRoleClaim<Guid>
                {
                    RoleId = role.Id,
                    ClaimType = "permission",
                    ClaimValue = Permissions.Create,
                }
            );
            foreach (var code in TeacherGuidanceGrants.Template)
                db.Set<GovernedRoleGrant>()
                    .Add(new(role.Id, code, grantedBy, clock.GetUtcNow()));
            db.Set<GovernanceAuditLog>()
                .Add(
                    new(
                        grantedBy,
                        TeacherGuidanceGrants.TemplateCreated,
                        "Role",
                        role.Id,
                        clock.GetUtcNow(),
                        Guid.NewGuid(),
                        new { permissions = TeacherGuidanceGrants.Template }
                    )
                );
            return role;
        }
        var claims = await db
            .RoleClaims.Where(x => x.RoleId == role.Id)
            .ToArrayAsync(ct);
        if (
            claims.Length != 1
            || claims[0].ClaimType != "permission"
            || claims[0].ClaimValue != Permissions.Create
            || !await db.Set<RoleGovernanceState>()
                .AnyAsync(x => x.RoleId == role.Id && x.ArchivedAt == null, ct)
            || !TeacherGuidanceGrants
                .Template.ToHashSet(StringComparer.Ordinal)
                .SetEquals(
                    await db.Set<GovernedRoleGrant>()
                        .Where(x => x.RoleId == role.Id)
                        .Select(x => x.PermissionCode)
                        .ToArrayAsync(ct)
                )
            || await db.UserRoles.AnyAsync(
                x =>
                    x.RoleId == role.Id
                    && !db.AccountStates.Any(s =>
                        s.UserId == x.UserId && s.AccountKind == "Teacher"
                    ),
                ct
            )
        )
            throw Conflict();
        return role;
    }

    private Task<Guid> ApplicationForTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        db.Set<TeacherDecisionReceipt>()
            .Where(x => x.TeacherId == teacherId)
            .Select(x => x.ApplicationId)
            .SingleAsync(ct);

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw Conflict();
        }
    }

    private static TeacherDecisionReceiptView Receipt(
        TeacherApplication app,
        Guid? teacherId
    ) => new(app.Id, app.Rev, app.Status.ToString(), teacherId);

    private static void Expect(Guid actor, Guid expected)
    {
        if (actor != expected)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Account changed; reload and retry."
            );
    }

    private static UseCaseException Missing() =>
        new(
            404,
            "teacher_application.not_found",
            "Application or Teacher not found."
        );

    private static UseCaseException Conflict() =>
        new(
            409,
            "identity.activation_conflict",
            "Partnership state changed. Refresh before retrying."
        );

    private static UseCaseException Denied() =>
        new(
            403,
            "identity.partnership_forbidden",
            "Eligible current account required."
        );
}
