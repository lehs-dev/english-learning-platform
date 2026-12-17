using EStudy.Domain.Engagement.Planning;
using EStudy.Domain.Learning.Attempts;
using EStudy.Domain.Retention.Cards;

namespace EStudy.Application.Engagement.Planning;

public interface IXpStore
{
    Task<LearningAttempt> AttemptAsync(
        Guid learnerId,
        long id,
        CancellationToken ct
    );
    Task<SectionProgress?> SectionAsync(
        Guid learnerId,
        long lessonId,
        CancellationToken ct
    );
    Task<IReadOnlySet<string>> GrantsAsync(
        Guid learnerId,
        long lessonId,
        Guid? section,
        CancellationToken ct
    );
    Task<CardReview> ReviewAsync(
        Guid learnerId,
        long reviewId,
        CancellationToken ct
    );
    Task<bool> AwardedReviewAsync(long reviewId, CancellationToken ct);
    Task<bool> AwardedDayAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    );
    Task<DailyProgress?> ProgressAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    );
    Task<XpAward?> GrantAsync(long id, CancellationToken ct);
    Task<XpAward?> ReversalAsync(
        Guid actor,
        Guid request,
        CancellationToken ct
    );
    Task<bool> ReversedAsync(long id, CancellationToken ct);
    Task<LevelSummary?> LevelAsync(Guid learner, CancellationToken ct);
    Task<IReadOnlyList<LevelSummary>> RankingAsync(
        int count,
        CancellationToken ct
    );
    Task<IReadOnlyList<XpAward>> HistoryAsync(
        Guid learner,
        DateOnly day,
        CancellationToken ct
    );
    void Add(XpAward entry);
}
