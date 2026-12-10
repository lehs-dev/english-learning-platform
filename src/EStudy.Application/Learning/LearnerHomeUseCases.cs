using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Application.Retention;

namespace EStudy.Application.Learning;

public sealed record OpenLearningSessionDto(Guid SessionId, string LessonTitle, string Status);

public sealed record LearnerHomeDto(Guid AccountId, OpenLearningSessionDto? OpenSession, int DueVocabularyCount,
    PathSelectionDto? PathSelection, IReadOnlyList<ProgressEnrollmentDto> RecentEnrollments, long TotalXp, StudyDaySummary StudyDay);

public interface ILearnerHomeQueries
{
    Task<OpenLearningSessionDto?> LatestOpenSessionAsync(Guid learnerId, CancellationToken ct);
    Task<long> TotalXpAsync(Guid learnerId, CancellationToken ct);
}

public sealed class LearnerHomeUseCases(ILearnerHomeQueries home, IProgressQueries progress, IReviewQueries review,
    ICurriculumQueries curricula, LearnerOnboarding onboarding, TimeProvider clock, IStudyDayQueries studyDays)
{
    public async Task<LearnerHomeDto> GetAsync(Actor actor, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var now = clock.GetUtcNow();
        var open = await home.LatestOpenSessionAsync(actor.Id, ct);
        var due = await review.DueAsync(actor.Id, now, 1, 1, ct);
        var path = await curricula.ActiveSelectionAsync(actor.Id, ct);
        var recent = await progress.EnrollmentsAsync(actor.Id, 0, 3, ct);
        var totalXp = await home.TotalXpAsync(actor.Id, ct);
        var studyDay = await studyDays.CurrentAsync(actor.Id, now, ct);
        return new LearnerHomeDto(actor.Id, open, due.Total, path, recent, totalXp, studyDay);
    }
}
