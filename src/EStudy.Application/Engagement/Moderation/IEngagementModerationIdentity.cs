using EStudy.Application.Identity;

namespace EStudy.Application.Engagement;

public interface IEngagementModerationIdentity
{
    Task<MfaSessionIdentity?> ReadSessionAsync();
    Task<bool> HasLearnerStateAsync(Guid learnerId, CancellationToken ct);
    Task<bool> HasNonLearnerStateAsync(Guid learnerId, CancellationToken ct);
    Task<bool> HasLearningProfileAsync(Guid learnerId, CancellationToken ct);
    Task<IReadOnlySet<string>> ReadGovernanceGrantsAsync(
        Guid learnerId,
        CancellationToken ct
    );
}
