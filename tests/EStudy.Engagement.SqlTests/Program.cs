using System.Security.Cryptography;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Engagement;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Isolated SQL acceptance host only; no production route, command or authority adapter.
if (args.Length != 3 || Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") != "Development" ||
    Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") != "Development")
    throw new InvalidOperationException("Development acceptance host requires actor and two learner IDs.");
var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ConnectionStrings__StudyDb"));
if (connection.DataSource.Split(',')[0] is not ("localhost" or "127.0.0.1") ||
    !connection.InitialCatalog.StartsWith("EStudyM0Engagement", StringComparison.Ordinal))
    throw new InvalidOperationException("Use an isolated local EStudyM0Engagement database.");
var actor = Guid.Parse(args[0]);
var learner = Guid.Parse(args[1]);
var other = Guid.Parse(args[2]);
if (new[] { actor, learner, other }.Distinct().Count() != 3) throw new InvalidOperationException("Distinct actors required.");
var options = new DbContextOptionsBuilder<StudyDbContext>().UseSqlServer(connection.ConnectionString).Options;
var authority = new FixtureAuthority(actor, learner, other);
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
var ct = deadline.Token;
StudyDbContext Open() => new(options);
await using var db = Open();
var grants = await db.Set<XpLedgerEntry>().AsNoTracking().Where(x => x.LearnerId == learner && x.Kind == XpGrantKind.DueReview)
    .OrderBy(x => x.Id).ToArrayAsync(ct);
Check(grants.Length == 2 && grants.All(x => x.Delta == 2), "Expected two real committed review grants.");
var original = grants[0];
var clock = new FixtureClock(original.OccurredAt.AddDays(2));
EngagementModerationStore Store(StudyDbContext context) => new(context, new StudyDayStore(context, new UnusedUnitOfWork()), new LockCheckingAuthority(context, authority), clock);
// The outer boundary cannot be acquired after a learner transaction.
await using (var nestedContext = Open())
{
    await using var learnerTransaction = await new StudyDayStore(nestedContext, new UnusedUnitOfWork()).BeginAsync(learner, ct);
    try
    {
        await using var unexpected = await GovernanceSecurityTransaction.BeginAsync(nestedContext, ct);
        throw new Exception("Expected nested governance rejection.");
    }
    catch (InvalidOperationException ex) when (ex.Message == "Governance must start the outer transaction.") { }
}
// A second physical SQL connection cannot enter the same governance boundary
// before the owner releases it. Probe without a timing-based assertion.
await using (var ownerContext = Open())
await using (var competingContext = Open())
{
    await using var ownerTransaction = await GovernanceSecurityTransaction.BeginAsync(ownerContext, ct);
    await using var competingTransaction = await competingContext.Database.BeginTransactionAsync(ct);
    var resource = GovernanceSecurityTransaction.Resource;
    var canAcquire = await competingContext.Database.SqlQuery<int>(
        $"SELECT APPLOCK_TEST('public', {resource}, 'Exclusive', 'Transaction') AS [Value]").SingleAsync(ct);
    Check(canAcquire == 0, "Concurrent SQL connection must not acquire governance lock.");
    await ownerTransaction.RollbackAsync(ct);
    canAcquire = await competingContext.Database.SqlQuery<int>(
        $"SELECT APPLOCK_TEST('public', {resource}, 'Exclusive', 'Transaction') AS [Value]").SingleAsync(ct);
    Check(canAcquire == 1, "Rollback releases governance lock.");
    await competingTransaction.RollbackAsync(ct);
}
Console.WriteLine("PASS governance SQL lock: outer transaction required, exclusive across connections, rollback releases.");
// A grant read must not use a stale tracked role claim or expand catalogue-only claims.
// This fixture rolls back its own role/membership changes; no additional registration.
await using (var grantContext = Open())
{
    await using var grantTransaction = await GovernanceSecurityTransaction.BeginAsync(grantContext, ct);
    var initial = await CurrentIdentityGrants.ReadAsync(grantContext, actor, ct);
    var addedCode = Permissions.All.First(code => !initial.Contains(code));
    var roleId = Guid.NewGuid();
    var roleName = "GovernanceFixture-" + roleId.ToString("N");
    grantContext.Roles.Add(new IdentityRole<Guid>(roleName) { Id = roleId, NormalizedName = roleName.ToUpperInvariant() });
    grantContext.UserRoles.Add(new IdentityUserRole<Guid> { UserId = actor, RoleId = roleId });
    var trackedClaim = new IdentityRoleClaim<Guid> { RoleId = roleId, ClaimType = "permission", ClaimValue = addedCode };
    grantContext.RoleClaims.Add(trackedClaim);
    grantContext.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = roleId, ClaimType = "permission", ClaimValue = Permissions.ReadAudit });
    await grantContext.SaveChangesAsync(ct);
    var granted = await CurrentIdentityGrants.ReadAsync(grantContext, actor, ct);
    Check(granted.SetEquals(initial.Append(addedCode)), "Exact union includes current runtime grant only.");
    await grantContext.RoleClaims.Where(c => c.Id == trackedClaim.Id).ExecuteDeleteAsync(ct);
    Check(grantContext.Entry(trackedClaim).State == EntityState.Unchanged, "Fixture retains stale tracked claim.");
    Check((await CurrentIdentityGrants.ReadAsync(grantContext, actor, ct)).SetEquals(initial),
        "Fresh DB projection denies deleted tracked grant.");
    await grantTransaction.RollbackAsync(ct);
}
Console.WriteLine("PASS governance SQL projection: exact union, dormant claim denial, stale tracked grant denial.");
var key = Guid.NewGuid();
async Task<XpLedgerEntry> Reverse(Guid request, Guid grant, Guid owner, string reason = "fixture reviewed evidence")
{
    await using var context = Open();
    return await Store(context).ReverseAsync(actor, owner, grant, request, reason, ct);
}
async Task<LeaderboardModerationEvent> Change(Guid owner, Guid request, Guid? expected, bool exclude)
{
    await using var context = Open();
    return await Store(context).ChangeExclusionAsync(actor, owner, request, expected, exclude, "private moderation fixture", ct);
}
async Task Reject(Func<Task> action, int status)
{
    try
    {
        await action();
        throw new InvalidOperationException("Expected rejection.");
    }
    catch (UseCaseException ex) when (ex.Status == status) { }
}
async Task RejectDomain(Func<Task> action)
{
    try
    {
        await action();
        throw new InvalidOperationException("Expected domain rejection.");
    }
    catch (DomainException) { }
}
async Task RejectWrite(Func<Task> action)
{
    try
    {
        await action();
        throw new InvalidOperationException("Expected SQL rollback.");
    }
    catch (DbUpdateException) { }
}
var aliases = new LeaderboardAliases(RandomNumberGenerator.GetBytes(32));
var period = LeaderboardPeriod.At(LeaderboardPeriodKind.Daily, original.OccurredAt);
async Task<EStudy.Application.Engagement.LeaderboardSlice> Rank(Guid owner)
{
    await using var context = Open();
    return await new SqlLeaderboardQueries(context, aliases).RankAsync(owner, period, 0, 20, ct);
}
Check((await Rank(learner)).You?.Xp == 4, "Original earning period has both grants.");
authority.Allowed = false;
await Reject(() => Reverse(key, original.Id, learner), 403);
authority.Allowed = true;
await RejectDomain(() => Reverse(key, original.Id, learner, " "));
await Reject(() => Reverse(key, original.Id, other), 404);
var concurrent = await Task.WhenAll(Reverse(key, original.Id, learner), Reverse(key, original.Id, learner));
var reversed = concurrent[0];
Check(concurrent[1].Id == reversed.Id && reversed.Delta == -2 && reversed.OriginalGrantId == original.Id &&
    reversed.OccurredAt == original.OccurredAt && reversed.RecordedAt == clock.GetUtcNow(), "One exact reversal with original period.");
Check((await Reverse(key, original.Id, learner)).Id == reversed.Id, "Replay returns original outcome.");
await Reject(() => Reverse(Guid.NewGuid(), original.Id, learner), 409);
await Reject(() => Reverse(key, original.Id, learner, "different reason"), 409);
await RejectDomain(() => Reverse(Guid.NewGuid(), reversed.Id, learner));
authority.Allowed = false;
await Reject(() => Reverse(key, original.Id, learner), 403);
authority.Allowed = true;
Check((await Rank(learner)).You?.Xp == 2, "Reversal adjusts original earning period rather than moderation time.");
Check(await new ProgressStore(db).TotalXpAsync(learner, ct) == 2, "Signed ledger total.");
var unchanged = await db.Set<XpLedgerEntry>().AsNoTracking().SingleAsync(x => x.Id == original.Id, ct);
Check(unchanged.Delta == 2 && unchanged.OriginalGrantId == null && unchanged.OccurredAt == original.OccurredAt, "Original immutable.");
Check(await db.Set<XpLedgerEntry>().CountAsync(x => x.OriginalGrantId == original.Id, ct) == 1, "One reversal.");
Check(await db.Set<GovernanceAuditLog>().CountAsync(x => x.Action == "engagement.xp.reverse" && x.TargetId == original.Id, ct) == 1, "Atomic audit.");

await db.Database.ExecuteSqlRawAsync("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_EngagementFixture_Reverse CHECK (Action <> 'engagement.xp.reverse');", ct);
try
{
    await RejectWrite(() => Reverse(Guid.NewGuid(), grants[1].Id, learner));
}
finally { await db.Database.ExecuteSqlRawAsync("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_EngagementFixture_Reverse;", ct); }
Check(!await db.Set<XpLedgerEntry>().AnyAsync(x => x.OriginalGrantId == grants[1].Id, ct), "Audit failure rolls back reversal.");

var excludedKey = Guid.NewGuid();
var excludedRace = await Task.WhenAll(Change(other, excludedKey, null, true), Change(other, excludedKey, null, true));
var excluded = excludedRace[0];
Check(excludedRace[1].Id == excluded.Id && (await Rank(other)).You is null, "Concurrent exclusion replay, rank removed before paging.");
Check(await new ProgressStore(db).TotalXpAsync(other, ct) == 2, "Exclusion does not reverse XP.");
Check((await Rank(learner)).You?.Rank == 1, "Rank recalculated.");
await Reject(() => Change(other, Guid.NewGuid(), null, false), 409);
authority.Allowed = false;
await Reject(() => Change(other, excludedKey, null, true), 403);
authority.Allowed = true;
await db.Database.ExecuteSqlRawAsync("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_EngagementFixture_Reinstate CHECK (Action <> 'engagement.leaderboard.reinstate');", ct);
try
{
    await RejectWrite(() => Change(other, Guid.NewGuid(), excluded.Id, false));
}
finally { await db.Database.ExecuteSqlRawAsync("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_EngagementFixture_Reinstate;", ct); }
Check((await Rank(other)).You is null, "Failed audit rolls back reinstatement.");
var reinstated = await Change(other, Guid.NewGuid(), excluded.Id, false);
Check((await Rank(other)).You?.Xp == 2 && (await Rank(other)).You?.Rank == 1, "Audited reinstatement preserves XP and rank ties.");
Check((await Change(other, excludedKey, null, true)).Id == excluded.Id && (await Rank(other)).You is not null,
    "Old exclusion receipt replay does not re-exclude after reinstatement.");
var final = await Change(other, Guid.NewGuid(), reinstated.Id, true);
Check(final.Excluded && (await Rank(other)).You is null, "Independent exclusion applied.");
Check(await db.Set<LeaderboardModerationEvent>().CountAsync(x => x.LearnerId == other, ct) == 3, "Append-only moderation history.");
Check(await db.Set<GovernanceAuditLog>().CountAsync(x => x.TargetId == other && x.Action.StartsWith("engagement.leaderboard."), ct) == 3, "Exactly one audit for each committed event.");
Console.WriteLine("PASS E01/E03 SQL services: exact reversal, immutable original, original period, permission gate, replay/race, rollback, separate exclusion and reinstatement.");

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
sealed class FixtureClock(DateTimeOffset at) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => at;
}
sealed class FixtureAuthority(Guid actor, Guid learner, Guid other) : IEngagementModerationAuthority
{
    public bool Allowed { get; set; } = true;
    public Task RequireAsync(Guid actorId, Guid learnerId, EngagementModerationOperation operation, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!Allowed || actorId != actor || learnerId != learner && learnerId != other)
            throw new UseCaseException(403, "access.denied", "Fixture authority denied.");
        return Task.CompletedTask;
    }
}
// Verify the real SQL lock state at every fixture authority invocation.
// This is intentionally not a production authority adapter.
sealed class LockCheckingAuthority(StudyDbContext context, FixtureAuthority inner) : IEngagementModerationAuthority
{
    public async Task RequireAsync(Guid actorId, Guid learnerId, EngagementModerationOperation operation, CancellationToken ct)
    {
        var governance = GovernanceSecurityTransaction.Resource;
        var learner = $"EStudy:StudyDay:{learnerId:D}";
        var securityMode = await context.Database.SqlQuery<string>(
            $"SELECT APPLOCK_MODE('public', {governance}, 'Transaction') AS [Value]").SingleAsync(ct);
        var learnerMode = await context.Database.SqlQuery<string>(
            $"SELECT APPLOCK_MODE('public', {learner}, 'Transaction') AS [Value]").SingleAsync(ct);
        if (securityMode != "Exclusive" || learnerMode != "Exclusive")
            throw new InvalidOperationException("Moderation authority must run under both transaction locks.");
        await inner.RequireAsync(actorId, learnerId, operation, ct);
    }
}
sealed class UnusedUnitOfWork : IUnitOfWork
{
    public Task CommitAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task CommitReorderAsync(Guid courseId, CancellationToken ct) => throw new NotSupportedException();
}
