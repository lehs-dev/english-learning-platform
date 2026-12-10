using EStudy.Domain.Common;

namespace EStudy.Domain.Retention;

public enum RecallRating { Again, Hard, Good, Easy }

// Pure P-05 policy, no persistence or ambient time. Not FSRS.
public sealed record ReviewSchedule
{
    public const string PolicyVersion = "P-05/v1";
    private static readonly int[] Days = [1, 3, 7, 14, 30, 60, 90];
    public int Stage { get; }
    public DateTimeOffset DueAt { get; }

    public ReviewSchedule(int stage, DateTimeOffset dueAt)
    {
        if (stage is < 0 or > 6)
            throw new DomainException("review.invalid_stage", "Stage must be 0–6.");
        Stage = stage;
        DueAt = dueAt.ToUniversalTime();
    }

    public static ReviewSchedule NewlyAdded(DateTimeOffset now) => new(0, now);

    public bool IsDue(DateTimeOffset now) => DueAt <= now;

    public ReviewSchedule Rate(RecallRating rating, DateTimeOffset now)
    {
        var next = rating switch
        {
            RecallRating.Again => 0,
            RecallRating.Hard => Math.Max(0, Stage - 1),
            RecallRating.Good => Math.Min(6, Stage + 1),
            RecallRating.Easy => Math.Min(6, Stage + 2),
            _ => throw new DomainException("review.invalid_rating", "Invalid rating.")
        };
        now = now.ToUniversalTime();
        return new(next, rating == RecallRating.Again ? now.AddMinutes(10) : now.AddDays(Days[next]));
    }

    public ReviewTransition Review(RecallRating rating, DateTimeOffset now)
    {
        now = now.ToUniversalTime();
        return new(this, Rate(rating, now), rating, IsDue(now), now, PolicyVersion);
    }
}

// Immutable calculation result; the owning LearnerVocabulary must persist the
// schedule and a uniquely identified log in the same transaction.
public sealed record ReviewTransition(
    ReviewSchedule Previous, ReviewSchedule Next, RecallRating Rating,
    bool WasDue, DateTimeOffset ReviewedAt, string PolicyVersion)
{
    public bool DueXpEligible => WasDue && Rating is RecallRating.Hard or RecallRating.Good or RecallRating.Easy;
}
