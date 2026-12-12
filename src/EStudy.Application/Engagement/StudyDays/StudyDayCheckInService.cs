using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Engagement;

public sealed class StudyDayCheckInService(
    LearnerOnboardingService onboarding,
    IStudyDayCheckIn store,
    TimeProvider clock
)
{
    public async Task<StudyDayCheckInView> CheckInAsync(
        Actor actor,
        StudyDayCheckInInput input,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (input.ExpectedAccountId != actor.Id)
            throw new UseCaseException(
                409,
                "engagement.account_changed",
                "Account changed. Refresh and retry."
            );
        return new(
            actor.Id,
            await store.CheckInAsync(
                actor.Id,
                input.ExpectedDate,
                clock.GetUtcNow(),
                ct
            )
        );
    }
}
