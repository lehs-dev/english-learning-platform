using EStudy.Application.Common;

namespace EStudy.Application.Identity;

// Shared guard for current enrollment and future learning/session use cases.
public sealed class LearnerOnboardingService(
    ILearningProfileRepository repository
)
{
    public async Task RequireCompletedAsync(Actor actor, CancellationToken ct)
    {
        await RequireEligibleAsync(actor, ct);
        if (!await repository.ExistsAsync(actor.Id, ct))
            throw new UseCaseException(
                403,
                "profile.onboarding_required",
                "Complete learning profile before studying."
            );
    }

    public async Task RequireEligibleAsync(Actor actor, CancellationToken ct)
    {
        if (!await repository.CanUseLearnerProfileAsync(actor.Id, ct))
            throw new UseCaseException(
                403,
                "profile.not_eligible",
                "Learning profile is not available for this account."
            );
    }
}
