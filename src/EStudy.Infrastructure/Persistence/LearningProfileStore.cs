using EStudy.Application.Identity;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class LearningProfileStore(StudyDbContext db)
    : ILearningProfileRepository
{
    public Task<LearningProfile?> FindAsync(
        Guid userId,
        CancellationToken ct
    ) => db.LearningProfiles.SingleOrDefaultAsync(p => p.UserId == userId, ct);

    public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) =>
        db.LearningProfiles.AnyAsync(p => p.UserId == userId, ct);

    public void Add(LearningProfile profile) =>
        db.LearningProfiles.Add(profile);

    public Task<bool> CanUseLearnerProfileAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        db.Users.AnyAsync(
            u =>
                u.Id == userId
                && u.EmailConfirmed
                && !db.AccountStates.Any(s =>
                    s.UserId == userId
                    && (
                        s.AccountKind != "Learner"
                        || s.IsSuspended
                        || s.ActivationState != "Active"
                    )
                ),
            ct
        );
}
