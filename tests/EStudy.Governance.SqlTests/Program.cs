using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

// Isolated acceptance only. This proof source is never registered in runtime.
if (args.Length != 6 || args[0] is not ("exercise" or "reinstate") ||
    Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") != "Development" ||
    Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") != "Development")
    throw new InvalidOperationException("Development governance fixture requires mode and five account IDs.");
var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ConnectionStrings__StudyDb"));
if (connection.DataSource.Split(',')[0] is not ("localhost" or "127.0.0.1") ||
    !connection.InitialCatalog.StartsWith("EStudyM0Governance", StringComparison.Ordinal))
    throw new InvalidOperationException("Use an isolated local governance DB.");
var ids = args.Skip(1).Select(Guid.Parse).ToArray();
if (ids.Distinct().Count() != 5) throw new InvalidOperationException("Five distinct accounts required.");
var a = ids[0];
var b = ids[1];
var moderator = ids[2];
var learner = ids[3];
var other = ids[4];
var options = new DbContextOptionsBuilder<StudyDbContext>().UseSqlServer(connection.ConnectionString).Options;
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(150));
var ct = deadline.Token;
var now = DateTimeOffset.UtcNow;
var clock = new FixtureClock(now);
StudyDbContext Open() => new(options);
async Task<long> Epoch(Guid id)
{
    await using var db = Open();
    return await AuthorizationEpochs.ReadAsync(db, id, ct);
}
async Task<(Guid Revision, bool Suspended, string Stamp, long Epoch)> Account(Guid id)
{
    await using var db = Open();
    var state = await db.AccountStates.AsNoTracking().SingleAsync(s => s.UserId == id, ct);
    var stamp = await db.Users.AsNoTracking().Where(u => u.Id == id).Select(u => u.SecurityStamp!).SingleAsync(ct);
    return (state.Rev, state.IsSuspended, stamp, await AuthorizationEpochs.ReadAsync(db, id, ct));
}
async Task<GovernanceSessionProof> Proof(Guid id)
{
    var state = await Account(id);
    return new(id, Guid.NewGuid(), state.Stamp, state.Epoch, now.AddMinutes(-1), now.AddHours(1), now);
}
GovernanceMutationStore Store(StudyDbContext db, GovernanceSessionProof? proof) =>
    new(db, new FixtureProof(proof), new UpperInvariantLookupNormalizer(), new StudyDayStore(db, new UnusedUnitOfWork()), clock);
async Task<T> Act<T>(GovernanceSessionProof? proof, Func<GovernanceMutationStore, Task<T>> action)
{
    await using var db = Open();
    return await action(Store(db, proof));
}
async Task Reject(Func<Task> action, int status)
{
    try
    {
        await action();
        throw new InvalidOperationException("Expected denial.");
    }
    catch (UseCaseException ex) when (ex.Status == status) { }
}
async Task<(T? Value, int Status)> Attempt<T>(Func<Task<T>> action) where T : class
{
    try
    {
        return (await action(), 200);
    }
    catch (UseCaseException ex) { return (null, ex.Status); }
}
async Task<GovernedMembershipResult> Member(GovernanceSessionProof proof, Guid user, GovernedRoleResult role, bool assign)
{
    var epoch = await Epoch(user);
    return await Act(proof, s => s.ChangeMembershipAsync(user, role.RoleId, role.Revision, epoch, assign, ct));
}
static GovernedRoleResult Next(GovernedMembershipResult result) => new(result.RoleId, result.RoleRevision, false);
async Task<GovernedSuspensionResult> Suspend(GovernanceSessionProof proof, Guid target, bool suspend, string reason = "fixture reviewed evidence")
{
    var state = await Account(target);
    return await Act(proof, s => s.ChangeSuspensionAsync(target, state.Revision, suspend, reason, ct));
}

if (args[0] == "reinstate")
{
    var beforeReinstate = await Account(learner);
    Check(beforeReinstate.Suspended, "Target must be suspended beforeReinstate reinstatement.");
    var result = await Suspend(await Proof(moderator), learner, false, "fixture review resolved");
    var after = await Account(learner);
    Check(!after.Suspended && result.Revision == after.Revision && after.Stamp != beforeReinstate.Stamp && after.Epoch == beforeReinstate.Epoch + 1,
        "Reinstate must rotate stamp/epoch and preserve account.");
    await using var db = Open();
    Check(await db.Set<AccountSuspensionEvent>().CountAsync(x => x.UserId == learner, ct) == 2, "Immutable suspension/reinstatement reason history.");
    Check(await db.Set<GovernanceAuditLog>().CountAsync(x => x.TargetId == learner && (x.Action == "users.suspend" || x.Action == "users.reinstate"), ct) == 2,
        "One audit per committed transition.");
    Console.WriteLine("PASS A02 SQL reinstate: stamp/epoch and history.");
    return;
}

Guid coreOne, coreTwo;
await using (var db = Open())
{
    await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
    Guid Role(string[] legacy, string[] governed, params Guid[] members)
    {
        var id = Guid.NewGuid();
        var name = "GV-fixture-" + id.ToString("N");
        db.Roles.Add(new IdentityRole<Guid>(name) { Id = id, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = Guid.NewGuid().ToString("D") });
        db.Set<RoleGovernanceState>().Add(new(id));
        foreach (var code in legacy)
            db.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = id, ClaimType = "permission", ClaimValue = code });
        foreach (var code in governed)
            db.Set<GovernedRoleGrant>().Add(new(id, code, a, now));
        foreach (var member in members)
            db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = member, RoleId = id });
        return id;
    }
    coreOne = Role([Permissions.AdminAccess, Permissions.ManageRoles, Permissions.Create, Permissions.Review], [], a, b);
    coreTwo = Role([Permissions.AssignRoles], [Permissions.SuspendUsers, Permissions.ReinstateUsers, Permissions.ConfigureSystem, Permissions.ReadAudit], a, b);
    _ = Role([Permissions.AdminAccess], [Permissions.SuspendUsers, Permissions.ReinstateUsers], moderator);
    // Dormant legacy claim never authorizes system.configure.
    db.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = coreOne, ClaimType = "permission", ClaimValue = Permissions.ConfigureSystem });
    foreach (var user in new[] { a, b, moderator })
    {
        var scope = await db.Set<AccountGovernanceState>().SingleAsync(s => s.UserId == user, ct);
        scope.ChangeScopes(true, false);
    }
    await AuthorizationEpochs.AdvanceAsync(db, [a, b, moderator], ct);
    await db.SaveChangesAsync(ct);
    await tx.CommitAsync(ct);
}
var proofA = await Proof(a);
var proofB = await Proof(b);
var proofModerator = await Proof(moderator);
await using (var db = Open())
{
    Check(GovernancePolicy.HasSuperAdminCapabilities(await CurrentIdentityGrants.ReadGovernanceAsync(db, a, ct)), "Super Admin is union across two roles.");
    Check(!(await CurrentIdentityGrants.ReadAsync(db, a, ct)).Contains(Permissions.SuspendUsers), "New code does not leak into starter runtime.");
    Check(!GovernancePolicy.HasSuperAdminCapabilities(await CurrentIdentityGrants.ReadGovernanceAsync(db, moderator, ct)), "Scoped moderator is not Super Admin.");
}
await Reject(() => Act(null, s => s.CreateRoleAsync("no proof", [], ct)), 403);
await Reject(() => Act(proofA with { StepUpAt = now.AddMinutes(-6) }, s => s.CreateRoleAsync("stale stepup", [], ct)), 403);
await Reject(() => Act(proofA, s => s.CreateRoleAsync("protected", [Permissions.AdminAccess], ct)), 403);
await Reject(() => Act(proofA, s => s.CreateRoleAsync("unknown", ["content.Create"], ct)), 400);
await Reject(() => Act(proofA, s => s.CreateRoleAsync("outside actor grant", [Permissions.Publish], ct)), 403);
var role = await Act(proofA, s => s.CreateRoleAsync("GV editable", [Permissions.Create], ct));
await Reject(() => Act(proofA, s => s.UpdateRoleAsync(role.RoleId, "stale", "GV editable", [Permissions.Review], ct)), 409);
var selfEpoch = await Epoch(a);
await Reject(() => Act(proofA, s => s.ChangeMembershipAsync(a, role.RoleId, role.Revision, selfEpoch, true, ct)), 403);
role = Next(await Member(proofA, learner, role, true));
role = Next(await Member(proofA, other, role, true));
var learnerEpoch = await Epoch(learner);
var otherEpoch = await Epoch(other);
var originalRevision = role.Revision;
role = await Act(proofA, s => s.UpdateRoleAsync(role.RoleId, role.Revision, "GV editable", [Permissions.Review], ct));
Check(await Epoch(learner) == learnerEpoch + 1 && await Epoch(other) == otherEpoch + 1, "Role edits invalidate all affected users.");
await using (var db = Open())
{
    var effective = await CurrentIdentityGrants.ReadAsync(db, learner, ct);
    Check(effective.Contains(Permissions.Review) && !effective.Contains(Permissions.Create), "Current effective grant changed.");
}
await Reject(() => Act(proofA, s => s.UpdateRoleAsync(role.RoleId, originalRevision, "GV editable", [], ct)), 409);
await Reject(() => Act(proofA, s => s.ArchiveRoleAsync(role.RoleId, role.Revision, ct)), 409);
role = Next(await Member(proofB, a, role, true));
proofA = await Proof(a);
await Reject(() => Act(proofA, s => s.UpdateRoleAsync(role.RoleId, role.Revision, "GV editable", [Permissions.Create], ct)), 403);
role = Next(await Member(proofB, a, role, false));
proofA = await Proof(a);
var staleB = proofB;
role = Next(await Member(proofA, b, role, true));
await Reject(() => Act(staleB, s => s.CreateRoleAsync("stale epoch", [], ct)), 403);
role = Next(await Member(proofA, b, role, false));
role = Next(await Member(proofA, b, role, true));
await Reject(() => Act(staleB, s => s.CreateRoleAsync("regranted stale epoch", [], ct)), 403);
role = Next(await Member(proofA, b, role, false));
proofB = await Proof(b);
role = Next(await Member(proofA, learner, role, false));
role = Next(await Member(proofA, other, role, false));
role = await Act(proofA, s => s.ArchiveRoleAsync(role.RoleId, role.Revision, ct));
Check(role.Archived, "Archive keeps stable role identity.");
var currentEpoch = await Epoch(learner);
await Reject(() => Act(proofA, s => s.ChangeMembershipAsync(learner, role.RoleId, role.Revision, currentEpoch, true, ct)), 409);
await Reject(() => Act(proofA, s => s.CreateRoleAsync("gv EDITABLE", [], ct)), 409);

var raceRole = await Act(proofA, s => s.CreateRoleAsync("GV race", [Permissions.Create], ct));
var raceEpoch = await Epoch(learner);
var grants = await Task.WhenAll(
    Attempt(() => Act(proofA, s => s.ChangeMembershipAsync(learner, raceRole.RoleId, raceRole.Revision, raceEpoch, true, ct))),
    Attempt(() => Act(proofB, s => s.ChangeMembershipAsync(learner, raceRole.RoleId, raceRole.Revision, raceEpoch, true, ct))));
Check(grants.Count(x => x.Status == 200) == 1 && grants.Count(x => x.Status == 409) == 1, "Concurrent grant has one winner.");
raceRole = Next(grants.Single(x => x.Value is not null).Value!);
raceEpoch = await Epoch(learner);
var grantRevoke = await Task.WhenAll(
    Attempt(() => Act(proofA, s => s.ChangeMembershipAsync(learner, raceRole.RoleId, raceRole.Revision, raceEpoch, false, ct))),
    Attempt(() => Act(proofB, s => s.ChangeMembershipAsync(learner, raceRole.RoleId, raceRole.Revision, raceEpoch, true, ct))));
Check(grantRevoke.Count(x => x.Status == 200) == 1 && grantRevoke.Count(x => x.Status == 409) == 1, "Concurrent grant/revoke has one winner.");
await using (var db = Open())
{
    Check(!await db.UserRoles.AnyAsync(x => x.RoleId == raceRole.RoleId && x.UserId == learner, ct), "Revocation wins without duplicate membership.");
}

// Controlled fixture revokes and restores one of B's protected memberships.
// The old proof remains invalid after the same capability union returns.
var revokedProof = proofB;
foreach (var restore in new[] { false, true })
{
    await using var db = Open();
    await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
    if (restore)
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = b, RoleId = coreTwo });
    else
        db.UserRoles.Remove(await db.UserRoles.SingleAsync(x => x.UserId == b && x.RoleId == coreTwo, ct));
    await AuthorizationEpochs.AdvanceAsync(db, [b], ct);
    await db.SaveChangesAsync(ct);
    await tx.CommitAsync(ct);
    await Reject(() => Act(revokedProof, s => s.CreateRoleAsync("revoked proof", [], ct)), 403);
}
proofB = await Proof(b);
await Reject(() => Suspend(proofModerator, a, true), 404); // underlying Learner is Admin protected
await Reject(() => Suspend(proofA, a, true), 403);
await Reject(() => Suspend(proofModerator, learner, true, " "), 400);

var before = await Account(learner);
await using (var db = Open())
{
    await db.Database.ExecuteSqlRawAsync("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_GVFixture_Audit CHECK (Action <> 'users.suspend');", ct);
    try
    {
        try
        {
            await Suspend(proofModerator, learner, true);
            throw new InvalidOperationException("Expected audit write failure.");
        }
        catch (DbUpdateException) { }
    }
    finally { await db.Database.ExecuteSqlRawAsync("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_GVFixture_Audit;", ct); }
}
Check(await Account(learner) == before, "Audit rollback preserves stamp, revision, epoch and suspension state.");
await using (var db = Open())
    Check(!await db.Set<AccountSuspensionEvent>().AnyAsync(x => x.UserId == learner, ct), "Audit rollback leaves no reason history.");

var stateA = await Account(a);
var stateB = await Account(b);
var lastRace = await Task.WhenAll(
    Attempt(() => Act(proofA, s => s.ChangeSuspensionAsync(b, stateB.Revision, true, "race", ct))),
    Attempt(() => Act(proofB, s => s.ChangeSuspensionAsync(a, stateA.Revision, true, "race", ct))));
Check(lastRace.Count(x => x.Status == 200) == 1 && lastRace.Count(x => x.Status == 403) == 1,
    "Concurrent mutual suspension leaves one active structural Super Admin.");
var loser = lastRace.Single(x => x.Value is not null).Value!.UserId;
var winner = loser == a ? b : a;
await Suspend(await Proof(winner), loser, false, "restore fixture after race");
await Reject(() => Act(loser == a ? proofA : proofB, s => s.CreateRoleAsync("old proof after reinstatement", [], ct)), 403);

// Direct rollback-only structural invariant probe: temporary lockout is not
// loss of structural capability; two suspended candidates must be denied.
await using (var db = Open())
{
    await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
    var aState = await db.AccountStates.SingleAsync(s => s.UserId == a, ct);
    var bState = await db.AccountStates.SingleAsync(s => s.UserId == b, ct);
    aState.ChangeSuspension(b, aState.Rev, true, "rollback probe", now);
    var bUser = await db.Users.SingleAsync(u => u.Id == b, ct);
    bUser.LockoutEnd = now.AddMinutes(15);
    await db.SaveChangesAsync(ct);
    var invariant = new GovernanceAuthority(db, new FixtureProof(null), clock);
    await invariant.RequireLastEligibleAsync(ct);
    bState.ChangeSuspension(a, bState.Rev, true, "rollback probe", now);
    await db.SaveChangesAsync(ct);
    await Reject(() => invariant.RequireLastEligibleAsync(ct), 409);
    await tx.RollbackAsync(ct);
}
proofModerator = await Proof(moderator);
var final = await Suspend(proofModerator, learner, true);
var afterFinal = await Account(learner);
Check(final.Suspended && afterFinal.Stamp != before.Stamp && afterFinal.Epoch == before.Epoch + 1,
    "Suspension changes state, stamp and epoch together.");
Console.WriteLine("PASS A01/A02 SQL: capability union, role lifecycle, scope/protected/self denial, revision/epoch, concurrent grants/revocation, audit rollback, last-admin and stale proof.");

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
sealed class FixtureClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
sealed class FixtureProof(GovernanceSessionProof? proof) : IGovernanceProofSource
{
    public Task<GovernanceSessionProof?> ReadCurrentAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(proof);
    }
}
sealed class UnusedUnitOfWork : IUnitOfWork
{
    public Task CommitAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task CommitReorderAsync(Guid courseId, CancellationToken ct) => throw new NotSupportedException();
}
