using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.AcademicDemo;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Identity;

internal sealed class TeacherPublicProfileStore(StudyDbContext db, MfaSessionContext session, GovernanceAuthority authority,
    IIdentityAccess identity, IConfiguration configuration, IHostEnvironment environment, TimeProvider clock) : ITeacherPublicProfiles
{
    private const int PageSize = 20;
    private DbSet<TeacherPublicProfile> Profiles => db.Set<TeacherPublicProfile>();
    private DbSet<TeacherProfileSnapshot> Snapshots => db.Set<TeacherProfileSnapshot>();

    private bool Academic => environment.IsDevelopment() && AcademicBootstrap.IsTarget(configuration);
    private IQueryable<Guid> EligibleTeachers => TeacherAccessQuery.EligibleTeachers(db, Permissions.ManageOwnTeacherProfile, Academic);
    private IQueryable<TeacherPublicProfile> Visible => TeacherAccessQuery.VisibleProfiles(db, Academic);

    private IQueryable<TeacherProfileSnapshot> PublicSnapshots =>
        from profile in Visible
        join snapshot in Snapshots.AsNoTracking() on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
        where snapshot.ProfileId == profile.Id && snapshot.Outcome == TeacherProfileStatus.Approved
        select snapshot;

    public async Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(string? search, string? level, int page, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var query = PublicSnapshots;
        if (!string.IsNullOrEmpty(search))
            query = query.Where(s => s.DisplayName.Contains(search) || s.Specialties.Contains(search));
        if (!string.IsNullOrEmpty(level)) query = query.Where(s => s.Levels.Contains("|" + level + "|"));
        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(s => s.DisplayName).ThenBy(s => s.ProfileId)
            .Skip((page - 1) * PageSize).Take(PageSize).ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(rows.Select(Public).ToArray(), page, total, PageSize);
    }

    public async Task<PublicTeacherProfile> PublicAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var row = await PublicSnapshots.SingleOrDefaultAsync(s => s.ProfileId == id, ct) ?? throw Missing();
        await tx.CommitAsync(ct);
        return Public(row);
    }

    public async Task<TeacherProfileView?> OwnAsync(CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var id = await RequireTeacherAsync(ct);
        var profile = await Profiles.AsNoTracking().SingleOrDefaultAsync(p => p.TeacherId == id, ct);
        var result = profile is null ? null : await ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<TeacherProfileView> EditAsync(TeacherProfileEdit input, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var teacherId = await RequireTeacherAsync(ct); Expect(teacherId, input.ExpectedAccountId);
        var profile = await Profiles.SingleOrDefaultAsync(p => p.TeacherId == teacherId, ct);
        if ((profile is null) != (input.ExpectedRevision is null)) throw Conflict();
        if (profile is null)
        {
            profile = new(Guid.NewGuid(), teacherId, Guid.NewGuid());
            Profiles.Add(profile);
        }
        Change(() => profile.Edit(input.ExpectedRevision ?? profile.Revision, Guid.NewGuid(), input.DisplayName,
            input.Introduction, input.Specialties, input.Experience, input.Levels));
        Audit(teacherId, "teachers.profile.edit", profile);
        await SaveAsync(ct);
        var result = await ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public Task<TeacherProfileView> SubmitAsync(TeacherProfileCommand input, CancellationToken ct) => OwnChangeAsync(input, false, ct);
    public Task<TeacherProfileView> HideAsync(TeacherProfileCommand input, CancellationToken ct) => OwnChangeAsync(input, true, ct);

    private async Task<TeacherProfileView> OwnChangeAsync(TeacherProfileCommand input, bool hide, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var teacherId = await RequireTeacherAsync(ct); Expect(teacherId, input.ExpectedAccountId);
        var profile = await Profiles.SingleOrDefaultAsync(p => p.TeacherId == teacherId, ct) ?? throw Missing();
        Change(() =>
        {
            if (hide) profile.Hide(input.ExpectedRevision, Guid.NewGuid());
            else profile.Submit(input.ExpectedRevision, Guid.NewGuid(), clock.GetUtcNow());
        });
        Audit(teacherId, hide ? "teachers.profile.hide" : "teachers.profile.submit", profile);
        await SaveAsync(ct);
        var result = await ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    private IQueryable<TeacherPublicProfile> Reviewable(Guid actorId) =>
        Profiles.Where(p => EligibleTeachers.Contains(p.TeacherId) && p.TeacherId != actorId &&
            !db.Set<TeacherAccountLink>().Any(l => l.TeacherId == p.TeacherId && l.LearnerId == actorId));

    private async Task<Guid> RequireReviewerAsync(bool stepUp, CancellationToken ct)
    {
        if (Academic)
        {
            var ticket = await session.ReadAsync() ?? throw GovernanceAuthority.Denied();
            var active = await db.Users.AsNoTracking().AnyAsync(user => user.Id == ticket.UserId &&
                user.SecurityStamp == ticket.Stamp && (!user.LockoutEnabled || user.LockoutEnd == null ||
                    user.LockoutEnd <= clock.GetUtcNow()), ct);
            var reviewer = active && ticket.ExpiresAt > clock.GetUtcNow() ? await identity.GetActorAsync(ticket.UserId, ct) : null;
            if (reviewer?.AccountKind != "Admin" || !reviewer.Has(Permissions.AdminAccess) ||
                !reviewer.Has(Permissions.Review) || !reviewer.Has(Permissions.TeacherApplicationReview))
                throw GovernanceAuthority.Denied();
            return reviewer.Id;
        }
        var actor = await authority.RequireAsync(Permissions.TeacherProfileReview, false, stepUp, ct);
        if (!actor.Scopes.Contains(UserManagementScope.AllTeachers)) throw GovernanceAuthority.Denied();
        return actor.UserId;
    }

    public async Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(int page, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var actor = await RequireReviewerAsync(false, ct);
        var query = Reviewable(actor).AsNoTracking().Where(p => p.Status == TeacherProfileStatus.Pending);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(p => p.SubmittedAt).ThenBy(p => p.Id).Skip((page - 1) * PageSize).Take(PageSize).ToArrayAsync(ct);
        var ids = rows.Select(p => p.Id).ToArray();
        var snapshotIds = rows.Where(p => p.ApprovedSnapshotId.HasValue).Select(p => p.ApprovedSnapshotId!.Value).ToArray();
        var snapshots = await Snapshots.AsNoTracking().Where(s => snapshotIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, ct);
        var visible = (await Visible.Where(p => ids.Contains(p.Id)).Select(p => p.Id).ToArrayAsync(ct)).ToHashSet();
        var views = rows.Select(p => View(p, p.ApprovedSnapshotId is Guid id ? snapshots.GetValueOrDefault(id) : null, visible.Contains(p.Id))).ToArray();
        await tx.CommitAsync(ct);
        return new(views, page, total, PageSize);
    }

    public async Task<TeacherProfileView> DetailAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var actor = await RequireReviewerAsync(false, ct);
        var profile = await Reviewable(actor).AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct) ?? throw Missing();
        var result = await ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<TeacherProfileView> DecideAsync(Guid id, TeacherProfileDecision input, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var actor = await RequireReviewerAsync(true, ct); Expect(actor, input.ExpectedAccountId);
        // The eligibility query composes no-tracking subqueries. Keep it read-only;
        // load the scoped aggregate separately for mutation under the same lock.
        if (!await Reviewable(actor).AnyAsync(p => p.Id == id, ct)) throw Missing();
        var profile = await Profiles.AsTracking().SingleAsync(p => p.Id == id, ct);
        var outcome = input.Outcome switch
        {
            "Approve" => TeacherProfileStatus.Approved, "Reject" => TeacherProfileStatus.Rejected,
            "Return" => TeacherProfileStatus.Returned, _ => throw new UseCaseException(400, "teacher_profile.invalid_decision", "Invalid decision.")
        };
        var epoch = await AuthorizationEpochs.ReadAsync(db, profile.TeacherId, ct);
        TeacherProfileSnapshot snapshot;
        try { snapshot = profile.Decide(input.ExpectedRevision, Guid.NewGuid(), actor, outcome, input.Reason, epoch, clock.GetUtcNow()); }
        catch (DomainException ex) { throw Translate(ex); }
        Snapshots.Add(snapshot);
        db.ChangeTracker.DetectChanges();
        if (db.Entry(profile).State != EntityState.Modified ||
            db.Entry(profile).Property(p => p.Revision).OriginalValue != input.ExpectedRevision)
            throw new InvalidOperationException("Profile decision requires a tracked aggregate transition.");
        Audit(actor, "teachers.profile." + input.Outcome.ToLowerInvariant(), profile);
        await SaveAsync(ct);
        // Re-read actual SQL state before the outer transaction commits.
        var persisted = await Profiles.AsNoTracking().SingleAsync(p => p.Id == id, ct);
        if (persisted.Revision != snapshot.Id || persisted.Status != outcome ||
            (outcome == TeacherProfileStatus.Approved &&
             (persisted.ApprovedSnapshotId != snapshot.Id || persisted.VisibleEpoch != epoch)))
            throw new InvalidOperationException("Profile decision transition did not persist.");
        var result = await ViewAsync(persisted, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    private async Task<Guid> RequireTeacherAsync(CancellationToken ct)
    {
        var ticket = await session.ReadAsync() ?? throw GovernanceAuthority.Denied();
        if (ticket.ExpiresAt <= clock.GetUtcNow() ||
            !await EligibleTeachers.ContainsAsync(ticket.UserId, ct) ||
            !await db.Users.AnyAsync(u => u.Id == ticket.UserId && u.SecurityStamp == ticket.Stamp &&
                (!u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd <= clock.GetUtcNow()), ct))
            throw GovernanceAuthority.Denied();
        return ticket.UserId;
    }

    private async Task<TeacherProfileView> ViewAsync(TeacherPublicProfile profile, CancellationToken ct)
    {
        var approved = await Snapshots.AsNoTracking().SingleOrDefaultAsync(s => s.Id == profile.ApprovedSnapshotId && s.ProfileId == profile.Id, ct);
        return View(profile, approved, await Visible.AnyAsync(p => p.Id == profile.Id, ct));
    }

    private static TeacherProfileView View(TeacherPublicProfile p, TeacherProfileSnapshot? snapshot, bool visible) =>
        new(p.Id, p.Revision, p.Status.ToString(), p.DisplayName, p.Introduction, p.Specialties, p.Experience, Levels(p.Levels),
            p.ReviewReason, visible, snapshot is null ? null : Public(snapshot));
    private static PublicTeacherProfile Public(TeacherProfileSnapshot s) =>
        new(s.ProfileId, s.DisplayName, s.Introduction, s.Specialties, s.Experience, Levels(s.Levels));
    private static string[] Levels(string value) => value.Split('|', StringSplitOptions.RemoveEmptyEntries);
    private void Audit(Guid actor, string action, TeacherPublicProfile p) =>
        db.Set<GovernanceAuditLog>().Add(new(actor, action, "TeacherPublicProfile", p.Id, clock.GetUtcNow(), p.Revision,
            new { revision = p.Revision, status = p.Status.ToString() }));
    private async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw Conflict(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }) { throw Conflict(); }
    }
    private static void Change(Action action)
    {
        try { action(); }
        catch (DomainException ex) { throw Translate(ex); }
    }
    private static UseCaseException Translate(DomainException ex) => new(ex.Code == "teacher_profile.invalid" ? 400 : 409, ex.Code, ex.Message);
    private static void Expect(Guid actual, Guid expected)
    { if (actual != expected) throw new UseCaseException(409, "identity.account_changed", "Refresh the current account."); }
    private static UseCaseException Missing() => new(404, "teacher_profile.not_found", "Teacher profile not found.");
    private static UseCaseException Conflict() => new(409, "teacher_profile.conflict", "Refresh the profile and retry.");
}
