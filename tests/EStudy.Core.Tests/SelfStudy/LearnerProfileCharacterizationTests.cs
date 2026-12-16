using EStudy.Application.SelfStudy.Profiles;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;
using static EStudy.Domain.SelfStudy.StudyCalendar;

namespace EStudy.Core.Tests.SelfStudy;

internal static class LearnerProfileCharacterizationTests
{
    private static readonly Guid Learner = Guid.Parse(
        "12121212-1212-1212-1212-121212121212"
    );
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        20,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Learner-profile characterization",
            (
                "Preference validation precedes locking and stale revision precedes profile loading",
                ValidationOrder
            ),
            (
                "First preferences normalize the name and preserve onboarding defaults",
                FirstPreferences
            ),
            (
                "Preference updates preserve timezone and leaderboard settings while observing changed minutes",
                ExistingPreferences
            ),
            (
                "Rejected preference writes roll back domain changes and dispose without commit",
                RejectedWrite
            ),
            (
                "Attendance requires onboarding and keeps unique study days with the existing retention cap",
                Attendance
            )
        );

    private static StudyPreferences Request(Guid? revision = null) =>
        new(
            "  Learner name  ",
            "A2",
            "B1",
            "Giao tiếp",
            "IELTS",
            "Anh-Anh",
            30,
            true,
            false,
            revision
        );

    private static LearnerStudyProfileService Service(
        InMemoryLearnerStudy store
    ) => new(store, store, store, new TestClock(Now));

    private static async Task ValidationOrder()
    {
        var store = new InMemoryLearnerStudy();
        var service = Service(store);
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            service.SavePreferencesAsync(
                Learner,
                Request() with
                {
                    TargetLevel = "A1",
                },
                default
            )
        );
        Equal(0, store.Begins);
        await UseCaseErrorAsync(409, "profile.concurrent_update", () =>
            service.SavePreferencesAsync(
                Learner,
                Request(Guid.NewGuid()),
                default
            )
        );
        Equal(0, store.ProfileReads);
        Equal(false, store.LastTransaction!.Committed);
        Equal(true, store.LastTransaction.Disposed);
    }

    private static async Task FirstPreferences()
    {
        var store = new InMemoryLearnerStudy
        {
            Profile = LearnerStudyProfilePolicy.CreateDefault("Learner", false),
        };
        await Service(store).SavePreferencesAsync(Learner, Request(), default);
        Equal("Learner name", store.DisplayName);
        Equal("Learner name", store.Profile.Preferences.Name);
        Equal(true, store.Profile.Preferences.Onboarded);
        Equal(true, store.Profile.Preferences.Privacy);
        Equal<Guid?>(null, store.Profile.Preferences.Revision);
        Equal("Asia/Ho_Chi_Minh", store.Learning!.TimeZoneId);
        Equal("Anonymous", store.Learning.LeaderboardDisplayMode);
        Equal("UK", store.Learning.Accent);
        Equal<bool?>(false, store.MinutesChanged);
        Equal<bool?>(true, store.CreatingLearningProfile);
        Equal(1, store.Commits);
    }

    private static async Task ExistingPreferences()
    {
        var store = new InMemoryLearnerStudy
        {
            Learning = LearningProfile.Create(
                Learner,
                ProficiencyLevel.A1,
                "Study",
                "US",
                15,
                "Europe/London",
                "ShowName",
                "Alias",
                Guid.NewGuid(),
                Now.AddDays(-1)
            ),
        };
        await Service(store)
            .SavePreferencesAsync(
                Learner,
                Request(store.Learning.Rev),
                default
            );
        Equal("Europe/London", store.Learning.TimeZoneId);
        Equal("ShowName", store.Learning.LeaderboardDisplayMode);
        Equal("Alias", store.Learning.LeaderboardDisplayName);
        Equal(30, store.Learning.DailyMinutes);
        Equal<bool?>(true, store.MinutesChanged);
        Equal<bool?>(false, store.CreatingLearningProfile);
        var projected = LearnerStudyProfilePolicy.DashboardPreferences(
            store.Profile.Preferences with
            {
                TargetLevel = "A1",
            },
            store.Learning
        );
        Equal("A2", projected.TargetLevel);
        Equal<Guid?>(store.Learning.Rev, projected.Revision);
    }

    private static async Task RejectedWrite()
    {
        var store = new InMemoryLearnerStudy { RejectSave = true };
        await UseCaseErrorAsync(409, "profile.concurrent_update", () =>
            Service(store).SavePreferencesAsync(Learner, Request(), default)
        );
        Equal<LearningProfile?>(null, store.Learning);
        Equal("Learner", store.DisplayName);
        Equal("Learner", store.Profile.Preferences.Name);
        Equal(0, store.Commits);
        Equal(true, store.LastTransaction!.Disposed);
    }

    private static async Task Attendance()
    {
        var store = new InMemoryLearnerStudy
        {
            Profile = LearnerStudyProfilePolicy.CreateDefault("Learner", false),
        };
        var service = Service(store);
        await UseCaseErrorAsync(403, "academic.onboarding_required", () =>
            service.CheckInAsync(Learner, default)
        );
        Equal(0, store.Writes);
        store.Profile = LearnerStudyProfilePolicy.CreateDefault(
            "Learner",
            true
        );
        store.Profile.CheckIns = Enumerable
            .Range(1, 400)
            .Select(days => Day(Now).AddDays(-days))
            .ToArray();
        await service.CheckInAsync(Learner, default);
        await service.CheckInAsync(Learner, default);
        Equal(366, store.Profile.CheckIns.Length);
        Equal(Day(Now), store.Profile.CheckIns[0]);
        Equal(Day(Now).AddDays(-365), store.Profile.CheckIns[^1]);
        Equal(366, store.Profile.CheckIns.Distinct().Count());
    }
}
