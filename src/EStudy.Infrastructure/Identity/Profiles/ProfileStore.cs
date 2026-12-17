using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Profiles;

internal sealed class ProfileStore(PlatformDbContext db) : IProfileStore
{
    public async Task<IReadOnlyList<TeacherProfile>> PendingAsync(
        CancellationToken ct
    ) =>
        await (
            from t in db.Set<TeacherProfile>().AsNoTracking()
            join p in db.Set<AccountProfile>() on t.UserId equals p.UserId
            where
                t.State == "Pending"
                && p.State == "Active"
                && p.AccountKind == "Learner"
            orderby t.UserId
            select t
        ).ToListAsync(ct);

    public Task<bool> HasAdminAsync(CancellationToken ct) =>
        db.Set<AccountProfile>().AnyAsync(p => p.AccountKind == "Admin", ct);

    public async Task<AccountProfile?> AccountAsync(
        Guid id,
        CancellationToken ct
    )
    {
        var account = db.Set<AccountProfile>()
            .Local.SingleOrDefault(p => p.UserId == id);
        if (account is null)
            return await db.Set<AccountProfile>()
                .SingleOrDefaultAsync(p => p.UserId == id, ct);
        await db.Entry(account).ReloadAsync(ct);
        return account;
    }

    public Task<LearnerProfile?> LearnerAsync(Guid id, CancellationToken ct) =>
        db.Set<LearnerProfile>().SingleOrDefaultAsync(l => l.UserId == id, ct);

    public Task<TeacherProfile?> TeacherAsync(Guid id, CancellationToken ct) =>
        db.Set<TeacherProfile>().SingleOrDefaultAsync(t => t.UserId == id, ct);

    public async Task<IReadOnlyList<AuditEvent>> EventsAsync(
        string target,
        string key,
        CancellationToken ct
    ) =>
        await db.Set<AuditEvent>()
            .AsNoTracking()
            .Where(e => e.TargetType == target && e.TargetKey == key)
            .OrderByDescending(e => e.Id)
            .Take(100)
            .ToListAsync(ct);

    public void Add(AccountProfile profile) => db.Add(profile);

    public void Add(LearnerProfile learner) => db.Add(learner);

    public void Add(TeacherProfile teacher) => db.Add(teacher);

    public void Add(AuditEvent entry) => db.Add(entry);
}
