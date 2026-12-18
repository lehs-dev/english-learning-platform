using EStudy.Domain.Common;
using EStudy.Domain.Learning.Attempts;
using EStudy.Domain.Retention.Cards;

namespace EStudy.Domain.Engagement.Planning;

public sealed class XpAward
{
    private XpAward() { }

    public static long AccountLevel(long totalXp) => 1 + totalXp / 200;

    public long Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public DateOnly StudyDate { get; private set; }
    public string Kind { get; private set; } = null!;
    public long? LessonId { get; private set; }
    public long? AttemptId { get; private set; }
    public long? ReviewId { get; private set; }
    public long? OriginalGrantId { get; private set; }
    public Guid? ModeratedBy { get; private set; }
    public Guid? ModerationRequestId { get; private set; }
    public string? ModerationReason { get; private set; }
    public int Points { get; private set; }
    public DateTime AwardedAt { get; private set; }

    private static XpAward Grant(
        LearningDay day,
        string kind,
        int points,
        DateTime utc
    )
    {
        if (!day.Contains(utc))
            throw new DomainException(
                "xp.invalid_time",
                "Award time must be in this study day."
            );
        return new XpAward
        {
            LearnerId = day.LearnerId,
            StudyDate = day.StudyDate,
            Kind = kind,
            Points = points,
            AwardedAt = utc,
        };
    }

    public static XpAward? CheckIn(
        LearningDay day,
        bool already,
        DateTime utc
    ) =>
        day.CheckedInAt != null && !already
            ? Grant(day, "CheckIn", 15, utc)
            : null;

    public static XpAward? DailyPlan(
        LearningDay day,
        int tasks,
        int completed,
        bool already,
        DateTime utc
    ) =>
        day.CheckedInAt != null && tasks > 0 && tasks == completed && !already
            ? Grant(day, "DailyPlan", 50, utc)
            : null;

    public static XpAward? Daily(
        LearningDay day,
        int tasks,
        int completed,
        bool previous,
        DateTime utc
    )
    {
        var points = DailyXpPolicy.PointsToAward(
            day.CheckedInAt != null,
            tasks,
            completed,
            previous
        );
        return points == 0 ? null : Grant(day, "Daily", points, utc);
    }

    public static IEnumerable<XpAward> Completion(
        LearningDay day,
        LearningAttempt attempt,
        bool perfect,
        IReadOnlySet<string> previous,
        DateTime utc
    )
    {
        if (
            attempt.LearnerId != day.LearnerId
            || attempt.Id <= 0
            || attempt.State != "Completed"
            || attempt.RetryOfId != null
            || attempt.EndedAt is not { } end
            || !day.Contains(end)
            || !attempt.IsSelfStudy
        )
            throw new DomainException(
                "xp.invalid_attempt",
                "A completed original attempt in this study day is required."
            );

        XpAward ForAttempt(string kind, int points)
        {
            var award = Grant(day, kind, points, utc);
            award.LessonId = attempt.LessonId;
            award.AttemptId = attempt.Id;
            return award;
        }

        if (!previous.Contains("Lesson"))
            yield return ForAttempt("Lesson", XpPoints.Lesson);
        if (perfect && attempt.ScorePct == 100 && !previous.Contains("Perfect"))
            yield return ForAttempt("Perfect", XpPoints.Perfect);
    }

    public static XpAward? DueReview(
        LearningDay day,
        CardReview review,
        DateTime utc
    )
    {
        if (review.Id <= 0 || !day.Contains(review.ReviewedAt))
            throw new DomainException(
                "xp.invalid_review",
                "Review must be in this study day."
            );
        if (
            review.Rating == "Again"
                && !review.Algorithm.StartsWith("v2:", StringComparison.Ordinal)
            || review.ReviewedAt < review.OldDueAt
        )
            return null;
        var award = Grant(day, "DueReview", XpPoints.DueReview, utc);
        award.ReviewId = review.Id;
        return award;
    }

    public XpAward Reverse(
        Guid admin,
        Guid requestId,
        string reason,
        DateTime utc
    )
    {
        if (
            Id <= 0
            || Points <= 0
            || admin == Guid.Empty
            || requestId == Guid.Empty
            || utc.Kind != DateTimeKind.Utc
            || utc < AwardedAt
            || string.IsNullOrWhiteSpace(reason)
            || reason.Length > 1000
        )
            throw new DomainException(
                "xp.invalid_reversal",
                "Reversals need a positive grant, administrator, request ID and reason."
            );
        return new XpAward
        {
            LearnerId = LearnerId,
            StudyDate = StudyDate,
            Kind = "Reversal",
            Points = -Points,
            OriginalGrantId = Id,
            ModeratedBy = admin,
            ModerationRequestId = requestId,
            ModerationReason = reason.Trim(),
            AwardedAt = utc,
        };
    }
}
