using EStudy.Application.Common;
using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Engagement.Planning;

namespace EStudy.Application.Engagement.Planning;

public sealed class StudyCalendar(
    IPlatformSession session,
    IPlanningStore plans,
    IProfileStore profiles
)
{
    // Every caller holds learner:{id} in a transaction. Persist the day before attaching any facts to it.
    internal async Task<LearningDay> CurrentAsync(
        Guid learner,
        DateTime utc,
        CancellationToken ct
    )
    {
        var previous = await plans.LastDayAsync(learner, ct);
        if (previous?.Contains(utc) == true)
            return previous;
        var settings = await profiles.LearnerAsync(learner, ct)
            ?? throw new UseCaseException(
                403,
                "learner.onboarding_required",
                "Complete onboarding first."
            );
        var day = LearningDay.Pin(
            learner,
            utc,
            TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZoneId),
            previous
        );
        plans.Add(day);
        await session.SaveAsync(ct);
        return day;
    }
}
