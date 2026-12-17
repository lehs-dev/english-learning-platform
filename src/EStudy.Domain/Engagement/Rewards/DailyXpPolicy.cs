namespace EStudy.Domain.Engagement;

public static class DailyXpPolicy
{
    public const int Points = 15;

    // Both counts cover only non-cancelled self-study tasks for the same
    // learner and pinned local date. A reversal does not reset eligibility.
    public static int PointsToAward(
        bool checkedIn,
        int taskCount,
        int completedCount,
        bool alreadyAwarded
    ) =>
        checkedIn
        && taskCount > 0
        && completedCount == taskCount
        && !alreadyAwarded
            ? Points
            : 0;
}
