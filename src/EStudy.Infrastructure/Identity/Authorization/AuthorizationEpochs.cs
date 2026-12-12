using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal static class AuthorizationEpochs
{
    internal static async Task<long> ReadAsync(
        StudyDbContext db,
        Guid userId,
        CancellationToken ct
    ) =>
        await db.Set<AccountGovernanceState>()
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => (long?)s.AuthorizationEpoch)
            .SingleOrDefaultAsync(ct)
        ?? 0;

    // Caller holds the shared governance lock and owns SaveChanges/commit.
    internal static async Task AdvanceAsync(
        StudyDbContext db,
        IEnumerable<Guid> users,
        CancellationToken ct
    )
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Authorization epoch requires the governance transaction."
            );
        var states = db.Set<AccountGovernanceState>();
        foreach (var batch in users.Distinct().OrderBy(id => id).Chunk(128))
        {
            // A changed security epoch terminates old sharing consent; no
            // reinstatement/regrant can silently revive the previous relation.
            // All relationship writers share the outer governance lock.
            var activeRelations = await db.Set<LearningRelationship>()
                .Where(r =>
                    r.EndedAt == null
                    && (
                        batch.Contains(r.TeacherId)
                        || batch.Contains(r.LearnerId)
                    )
                )
                .ToListAsync(ct);
            var now = DateTimeOffset.UtcNow;
            foreach (var relation in activeRelations)
            {
                if (relation.EndedAt.HasValue)
                    continue;
                relation.Revoke(
                    Guid.NewGuid(),
                    now < relation.ActivatedAt ? relation.ActivatedAt : now
                );
                db.Set<GovernanceAuditLog>()
                    .Add(
                        new(
                            null,
                            "teachers.relationship.revoke",
                            "LearningRelationship",
                            relation.Id,
                            relation.EndedAt!.Value,
                            relation.Revision,
                            new { reason = "authorization_changed" }
                        )
                    );
            }
            var existing = await states
                .Where(s => batch.Contains(s.UserId))
                .ToDictionaryAsync(s => s.UserId, ct);
            foreach (var id in batch)
            {
                if (!existing.TryGetValue(id, out var state))
                {
                    state = states.Local.FirstOrDefault(s => s.UserId == id);
                    if (state is null)
                    {
                        state = new AccountGovernanceState(id);
                        states.Add(state);
                    }
                }
                state.Advance();
            }
        }
    }
}
