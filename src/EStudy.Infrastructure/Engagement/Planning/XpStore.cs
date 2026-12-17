using EStudy.Application.Engagement.Planning;
using EStudy.Domain.Engagement.Planning;
using EStudy.Domain.Learning.Attempts;
using EStudy.Domain.Retention.Cards;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Engagement.Planning;

internal sealed class XpStore(PlatformDbContext db) : IXpStore
{
    public Task<LearningAttempt> AttemptAsync(
        Guid learnerId,
        long id,
        CancellationToken ct
    ) =>
        db.Set<LearningAttempt>()
            .SingleAsync(a => a.Id == id && a.LearnerId == learnerId, ct);

    public Task<SectionProgress?> SectionAsync(
        Guid learnerId,
        long lessonId,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<SectionProgress>(
                $"""
                SELECT l.SectionKey,COUNT(*) AS LessonCount,COUNT(p.FirstCompletedAt) AS CompletedCount
                FROM catalog.Lessons currentLesson
                JOIN catalog.Lessons l ON l.ClassId=currentLesson.ClassId AND l.SectionKey=currentLesson.SectionKey
                JOIN catalog.vAvailableLessons available WITH (HOLDLOCK) ON available.LessonId=l.Id
                LEFT JOIN study.vLessonProgress p ON p.LearnerId={learnerId} AND p.LessonId=l.Id
                WHERE currentLesson.Id={lessonId} AND currentLesson.SectionKey IS NOT NULL
                  AND EXISTS (SELECT 1 FROM catalog.vAvailableLessons WHERE LessonId={lessonId})
                GROUP BY l.SectionKey
                """
            )
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlySet<string>> GrantsAsync(
        Guid learnerId,
        long lessonId,
        Guid? section,
        CancellationToken ct
    ) =>
        await db.Set<XpAward>()
            .Where(x =>
                x.LearnerId == learnerId
                && (
                    (
                        x.LessonId == lessonId
                        && (x.Kind == "Lesson" || x.Kind == "Perfect")
                    ) || (section != null && x.SectionKey == section)
                )
            )
            .Select(x => x.Kind)
            .ToHashSetAsync(ct);

    public Task<CardReview> ReviewAsync(
        Guid learnerId,
        long reviewId,
        CancellationToken ct
    ) =>
        (
            from r in db.Set<CardReview>()
            join c in db.Set<ReviewCard>() on r.CardId equals c.Id
            where c.LearnerId == learnerId && r.Id == reviewId
            select r
        ).SingleAsync(ct);

    public Task<bool> AwardedReviewAsync(long reviewId, CancellationToken ct) =>
        db.Set<XpAward>().AnyAsync(x => x.ReviewId == reviewId, ct);

    public Task<bool> AwardedDayAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    ) =>
        db.Set<XpAward>()
            .AnyAsync(
                x =>
                    x.LearnerId == learnerId
                    && x.StudyDate == date
                    && x.Kind == "Daily",
                ct
            );

    public Task<DailyProgress?> ProgressAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<DailyProgress>(
                $"""
                SELECT TaskCount,CompletedCount FROM study.vDailyProgress
                WHERE LearnerId={learnerId} AND StudyDate={date}
                """
            )
            .SingleOrDefaultAsync(ct);

    public Task<XpAward?> GrantAsync(long id, CancellationToken ct) =>
        db.Set<XpAward>().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<XpAward?> ReversalAsync(
        Guid actor,
        Guid request,
        CancellationToken ct
    ) =>
        db.Set<XpAward>()
            .SingleOrDefaultAsync(
                x => x.ModeratedBy == actor && x.ModerationRequestId == request,
                ct
            );

    public Task<bool> ReversedAsync(long id, CancellationToken ct) =>
        db.Set<XpAward>().AnyAsync(x => x.OriginalGrantId == id, ct);

    public Task<LevelSummary?> LevelAsync(Guid learner, CancellationToken ct) =>
        db
            .Database.SqlQuery<LevelSummary>(
                $"""
                SELECT x.LearnerId,p.DisplayName,x.TotalXp,x.LevelNo,x.Label
                FROM study.vAccountLevels x JOIN app.Profiles p ON p.UserId=x.LearnerId
                WHERE x.LearnerId={learner}
                """
            )
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<LevelSummary>> RankingAsync(
        int count,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<LevelSummary>(
                $"""
                SELECT TOP ({count}) x.LearnerId,p.DisplayName,x.TotalXp,x.LevelNo,x.Label
                FROM study.vAccountLevels x JOIN app.vActiveLearners a ON a.UserId=x.LearnerId
                JOIN app.Learners l ON l.UserId=a.UserId JOIN app.Profiles p ON p.UserId=l.UserId
                WHERE l.InRanking=1 ORDER BY x.TotalXp DESC,x.LearnerId
                """
            )
            .ToListAsync(ct);

    public async Task<IReadOnlyList<XpAward>> HistoryAsync(
        Guid learner,
        DateOnly day,
        CancellationToken ct
    ) =>
        await db.Set<XpAward>()
            .AsNoTracking()
            .Where(x => x.LearnerId == learner && x.StudyDate == day)
            .OrderBy(x => x.Id)
            .ToListAsync(ct);

    public void Add(XpAward entry) => db.Add(entry);
}
