using EStudy.Core.Tests.Shared;
using EStudy.Domain.Engagement;
using static EStudy.Core.Tests.Shared.TestAssert;
using static EStudy.Domain.Engagement.DailyXpPolicy;

namespace EStudy.Core.Tests.Engagement;

internal static class DailyXpPolicyTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Daily XP policy",
            (
                "Check-in before the final task grants XP once on completion",
                () => Sync(() => VerifyOrder(checkedInFirst: true))
            ),
            ("Check-in after the final task grants XP once on check-in", () =>
                Sync(() => VerifyOrder(checkedInFirst: false))
            ),
            (
                "Empty, fully cancelled or inconsistent task totals grant no XP",
                () => Sync(InvalidTotals)
            ),
            ("Daily XP matches the existing ledger grant and reversal", () =>
                Sync(LedgerCompatibility)
            )
        );

    private static void VerifyOrder(bool checkedInFirst)
    {
        var first = PointsToAward(
            checkedIn: checkedInFirst,
            taskCount: 2,
            completedCount: checkedInFirst ? 1 : 2,
            alreadyAwarded: false
        );
        Equal(0, first);
        var second = PointsToAward(true, 2, 2, alreadyAwarded: first > 0);
        Equal(15, second);
        Equal(0, PointsToAward(true, 2, 2, alreadyAwarded: second > 0));
    }

    private static void InvalidTotals()
    {
        Equal(0, PointsToAward(true, 0, 0, false));
        Equal(0, PointsToAward(true, 1, 2, false));
        Equal(0, PointsToAward(true, -1, -1, false));
    }

    private static void LedgerCompatibility()
    {
        var grant = XpGrant.DailyGoal(Guid.NewGuid());
        var award = PointsToAward(true, 1, 1, false);
        Equal(15, award);
        Equal(award, grant.Delta);
        var reversal = XpReversal.Create(
            Guid.NewGuid(),
            grant.Kind,
            grant.Delta,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Duplicate import"
        );
        Equal(-award, reversal.Delta);
    }
}
