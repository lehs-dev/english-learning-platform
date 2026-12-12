namespace EStudy.Domain.Retention;

// Immutable calculation result; the owning LearnerVocabulary must persist the
// schedule and a uniquely identified log in the same transaction.
public sealed record ReviewTransition(
    ReviewSchedule Previous,
    ReviewSchedule Next,
    RecallRating Rating,
    bool WasDue,
    DateTimeOffset ReviewedAt,
    string PolicyVersion
)
{
    public bool DueXpEligible =>
        WasDue
        && Rating
            is RecallRating.Hard
                or RecallRating.Good
                or RecallRating.Easy;
}
