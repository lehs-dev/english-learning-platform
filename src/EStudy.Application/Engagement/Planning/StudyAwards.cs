using EStudy.Application.Common;
using EStudy.Domain.Engagement.Planning;

namespace EStudy.Application.Engagement.Planning;

public sealed class StudyAwards(
    IPlatformSession session,
    IPlanningStore plans,
    IXpStore xp,
    StudyCalendar calendar
) : IStudyAwards
{
    internal async Task<int> DailyAsync(
        LearningDay day,
        DateTime utc,
        CancellationToken ct
    )
    {
        var progress = await xp.ProgressAsync(day.LearnerId, day.StudyDate, ct);
        var award = XpAward.Daily(
            day,
            progress?.TaskCount ?? 0,
            progress?.CompletedCount ?? 0,
            await xp.AwardedDayAsync(day.LearnerId, day.StudyDate, ct),
            utc
        );
        if (award == null)
            return 0;
        xp.Add(award);
        await session.SaveAsync(ct);
        return award.Points;
    }

    public async Task<int> AwardCompletionAsync(
        Guid learnerId,
        long attemptId,
        bool perfect,
        DateTime utc,
        CancellationToken ct
    )
    {
        var attempt = await xp.AttemptAsync(learnerId, attemptId, ct);
        var day = await calendar.CurrentAsync(learnerId, utc, ct);
        Guid? section = null;
        if (attempt.ClassId is not null)
        {
            var progress = await xp.SectionAsync(
                learnerId,
                attempt.LessonId,
                ct
            );
            if (
                progress is { LessonCount: > 0 }
                && progress.CompletedCount == progress.LessonCount
            )
                section = progress.SectionKey;
        }
        else
        {
            var tasks = await plans.TasksAsync(learnerId, day.StudyDate, ct);
            var task = tasks.SingleOrDefault(t =>
                t.LessonId == attempt.LessonId && t.CompletedAttemptId == null
            );
            task?.Complete(day, attempt);
        }
        var grants = await xp.GrantsAsync(
            learnerId,
            attempt.LessonId,
            section,
            ct
        );
        int total = 0;
        foreach (
            var award in XpAward.Completion(
                day,
                attempt,
                perfect,
                section,
                grants,
                utc
            )
        )
        {
            total += award.Points;
            xp.Add(award);
        }
        await session.SaveAsync(ct);
        return total + await DailyAsync(day, utc, ct);
    }

    public async Task<int> AwardReviewAsync(
        Guid learnerId,
        long reviewId,
        DateTime utc,
        CancellationToken ct
    )
    {
        var review = await xp.ReviewAsync(learnerId, reviewId, ct);
        var day = await calendar.CurrentAsync(learnerId, utc, ct);
        var award = XpAward.DueReview(day, review, utc);
        if (award == null || await xp.AwardedReviewAsync(reviewId, ct))
            return 0;
        xp.Add(award);
        await session.SaveAsync(ct);
        return award.Points;
    }
}
