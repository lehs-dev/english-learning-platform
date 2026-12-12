using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Application.Retention;

namespace EStudy.Application.Learning;

public sealed class LearnerHomeService(
    ILearnerHomeQueries home,
    IProgressQueries progress,
    IVocabularyReviewQueries review,
    ICurriculumQueries curricula,
    LearnerOnboardingService onboarding,
    TimeProvider clock,
    IStudyDayQueries studyDays
)
{
    public async Task<LearnerHomeDto> GetAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var now = clock.GetUtcNow();
        var open = await home.LatestOpenSessionAsync(actor.Id, ct);
        var due = await review.DueAsync(actor.Id, now, 1, 1, ct);
        var path = await curricula.ActiveSelectionAsync(actor.Id, ct);
        var recent = await progress.EnrollmentsAsync(actor.Id, 0, 3, ct);
        var totalXp = await home.TotalXpAsync(actor.Id, ct);
        var studyDay = await studyDays.CurrentAsync(actor.Id, now, ct);
        return new LearnerHomeDto(
            actor.Id,
            open,
            due.Total,
            path,
            recent,
            totalXp,
            studyDay
        );
    }
}
