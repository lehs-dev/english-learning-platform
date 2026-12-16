using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class EngagementModerationIdentity(
    StudyDbContext db,
    MfaSessionContext session
) : IEngagementModerationIdentity
{
    public Task<MfaSessionIdentity?> ReadSessionAsync() => session.ReadAsync();

    public Task<bool> HasLearnerStateAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db.AccountStates.AnyAsync(
            row => row.UserId == learnerId && row.AccountKind == "Learner",
            ct
        );

    public Task<bool> HasNonLearnerStateAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db.AccountStates.AnyAsync(
            row => row.UserId == learnerId && row.AccountKind != "Learner",
            ct
        );

    public Task<bool> HasLearningProfileAsync(
        Guid learnerId,
        CancellationToken ct
    ) => db.LearningProfiles.AnyAsync(row => row.UserId == learnerId, ct);

    public async Task<IReadOnlySet<string>> ReadGovernanceGrantsAsync(
        Guid learnerId,
        CancellationToken ct
    ) => await CurrentIdentityGrants.ReadGovernanceAsync(db, learnerId, ct);
}
