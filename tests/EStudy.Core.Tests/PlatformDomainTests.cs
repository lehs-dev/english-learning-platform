using EStudy.Core.Tests.Shared;
using EStudy.Domain.Catalog;
using EStudy.Domain.Classroom;
using EStudy.Domain.Common;
using EStudy.Domain.Engagement.Planning;
using EStudy.Domain.Identity.Profiles;
using EStudy.Domain.Learning.Attempts;
using EStudy.Domain.Retention;
using EStudy.Domain.Retention.Cards;
using EStudy.Domain.Social;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests;

internal static class PlatformDomainTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();
    private static readonly DateTime Now = new(
        2026,
        3,
        8,
        12,
        0,
        0,
        DateTimeKind.Utc
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Platform domain",
            (
                "Rejected applicants can resubmit, approved teachers cannot return to pending",
                () => Sync(Teacher)
            ),
            (
                "Only the current class review permits opening, and only once",
                () => Sync(ClassReview)
            ),
            ("Published lesson content and scope stay immutable", () =>
                Sync(FrozenVersion)
            ),
            ("A quiz needs exactly one correct choice", () => Sync(Choices)),
            ("Manual class completion needs no work and has no grade", () =>
                Sync(Content)
            ),
            ("Test mode disallows help or revision after grading", () =>
                Sync(TestMode)
            ),
            ("Answers are graded separately from reveal eligibility", () =>
                Sync(Assisted)
            ),
            ("Media progress excludes paused intervals", () => Sync(Media)),
            ("Check-in respects the pinned DST day and first timestamp", () =>
                Sync(CheckIn)
            ),
            ("Rejected preferences cannot partially modify a learner", () =>
                Sync(Preferences)
            ),
            ("Shared schedules do not reward early or forgotten reviews", () =>
                Sync(Review)
            ),
            (
                "Friend ordering uses SQL GUID significance and requires consent",
                () => Sync(Friends)
            )
        );

    private static void Reject(Action act)
    {
        try
        {
            act();
        }
        catch (DomainException)
        {
            return;
        }
        throw new InvalidOperationException("Expected domain rejection.");
    }

    private static void Teacher()
    {
        var teacher = TeacherProfile.Apply(Owner, "BA", null);
        Reject(() => teacher.Decide(Owner, "Active", null, Now));
        Reject(() => teacher.Decide(Other, "Rejected", "  ", Now));
        teacher.Decide(Other, "Rejected", "Missing details", Now);
        teacher.Resubmit("MA", null);
        Equal<Guid?>(null, teacher.DecidedBy);
        teacher.Decide(Other, "Active", null, Now);
        teacher.Decide(Other, "Suspended", "Review", Now);
        Reject(() => teacher.Resubmit("MA", null));
        teacher.Decide(Other, "Active", null, Now);
        Equal("Active", teacher.State);
    }

    private static void ClassReview()
    {
        var classroom = TeachingClass.Create(
            Owner,
            1,
            "A",
            "First class",
            1,
            2,
            Now
        );
        var first = classroom.SubmitForReview(Owner, null, Now);
        Reject(() => classroom.SetGate(Owner, first, "Open"));
        classroom.Decide(first, Other, false, "Clarify", Now);
        var second = classroom.SubmitForReview(Owner, first, Now);
        Equal(false, first.IsCurrent);
        Reject(() => classroom.Decide(first, Other, true, null, Now));
        classroom.Decide(second, Other, true, null, Now);
        Equal("Closed", classroom.EffectiveState(second, true));
        Reject(() => classroom.SubmitForReview(Owner, second, Now));
        classroom.SetGate(Owner, second, "Open");
        Equal("Hidden", classroom.EffectiveState(second, false));
        classroom.SetHidden(true);
        Reject(() => classroom.SetGate(Owner, second, "Open"));
    }

    private static void FrozenVersion()
    {
        var lesson = Lesson.Create(Owner, "Grammar", null, null, null, Now);
        Reject(() => lesson.Move(1, null));
        Reject(() => lesson.CreateDraft(1, Owner, "Quiz", 1, 5, "Manual", Now));
        var draft = lesson.CreateDraft(
            1,
            Owner,
            "Read",
            1,
            5,
            "AllRequired",
            Now
        );
        var block = draft.AddBlock(1, "Text", "Read");
        draft.Publish(Owner, Now, [new(block, [])]);
        draft.Retire();
        Reject(() => draft.AddBlock(2, "Text", "Changed"));
        Reject(() => draft.Edit(lesson, "Changed", 1, 5, "AllRequired"));
    }

    private static void Choices()
    {
        var lesson = Lesson.Create(Owner, "Class", 1, 1, null, Now);
        var draft = lesson.CreateDraft(1, Owner, "Quiz", 1, 5, "Manual", Now);
        var block = draft.AddBlock(1, "Quiz", "Plural?");
        var first = block.AddChoice(1, "cats", true);
        Reject(() => draft.ValidatePublication([new(block, [first])]));
        Reject(() =>
            draft.ValidatePublication([
                new(block, [first, block.AddChoice(2, "dogs", true)]),
            ])
        );
        draft.ValidatePublication([
            new(block, [first, block.AddChoice(2, "cat", false)]),
        ]);
    }

    private static AttemptMaterial Material(params AttemptBlock[] blocks) =>
        new(1, 2, "Class", 3, "Live", "Manual", "Test", blocks);

    private static AttemptBlock Quiz() =>
        new(
            5,
            2,
            2,
            "Quiz",
            true,
            "Question",
            Hint: "Try",
            Options: [new(1, "Yes", true), new(2, "No", false)]
        );

    private static LearningAttempt Start(
        AttemptMaterial content,
        string intent = "Study"
    ) =>
        LearningAttempt.Start(
            Owner,
            content,
            Guid.NewGuid(),
            "Standard",
            intent,
            null,
            Now
        );

    private static void Content()
    {
        var material = Material(
            new AttemptBlock(4, 2, 1, "Text", true, "Read"),
            Quiz()
        );
        var attempt = Start(material);
        var read = attempt.Record(
            material,
            null,
            4,
            "Progress",
            null,
            null,
            null,
            Now
        );
        Equal(true, attempt.Evaluate(material, [read]).CanComplete);
        var empty = Start(material);
        Equal(true, empty.Evaluate(material, []).CanComplete);
        empty.Complete(material, [], Now);
        Equal("Completed", empty.State);
        Equal<decimal?>(null, empty.ScorePct);
        Reject(() => Start(material with { CompletionRule = "AllRequired" }));
        var wrong = attempt.Record(
            material,
            null,
            5,
            "Answer",
            2,
            null,
            null,
            Now
        );
        attempt.Complete(material, [wrong], Now);
        Equal<decimal?>(null, attempt.ScorePct);
        Reject(() =>
            attempt.Record(material, wrong, 5, "Answer", 1, null, null, Now)
        );
    }

    private static void TestMode()
    {
        var material = Material(Quiz()) with
        {
            Module = "Grammar",
            ClassId = null,
            CompletionRule = "AllRequired",
        };
        var attempt = Start(material, "Test");
        Reject(() =>
            attempt.Record(material, null, 5, "Hint", null, null, null, Now)
        );
        Reject(() =>
            attempt.Record(material, null, 5, "Reveal", null, null, null, Now)
        );
        Reject(() =>
            attempt.Record(material, null, 5, "Answer", 3, null, null, Now)
        );
        var result = attempt.Record(
            material,
            null,
            5,
            "Answer",
            2,
            null,
            null,
            Now
        );
        Reject(() =>
            attempt.Record(material, result, 5, "Answer", 1, null, null, Now)
        );
    }

    private static void Assisted()
    {
        var material = Material(Quiz()) with
        {
            Module = "Grammar",
            ClassId = null,
            CompletionRule = "AllRequired",
        };
        var attempt = Start(material);
        var result = attempt.Record(
            material,
            null,
            5,
            "Reveal",
            null,
            null,
            null,
            Now
        );
        attempt.Record(material, result, 5, "Answer", 1, null, null, Now);
        var score = attempt.Evaluate(material, [result]);
        Equal<decimal?>(100, score.ScorePct);
        Equal(false, score.IsPerfect);
    }

    private static void Media()
    {
        var material = Material(
            new AttemptBlock(
                4,
                2,
                1,
                "Video",
                true,
                AssetId: 1,
                StartMs: 2000,
                EndMs: 5000
            )
        ) with
        {
            Module = "Video",
            ClassId = null,
            CompletionRule = "AllRequired",
        };
        var attempt = Start(material);
        attempt.Pause(Now.AddSeconds(1));
        attempt.Resume(Now.AddMinutes(1));
        var seek = attempt.Record(
            material,
            null,
            4,
            "Progress",
            null,
            null,
            5000,
            Now.AddMinutes(1)
        );
        Equal(false, attempt.Evaluate(material, [seek]).CanComplete);
        attempt.Record(
            material,
            seek,
            4,
            "Progress",
            null,
            null,
            5000,
            Now.AddSeconds(62)
        );
        Equal(true, attempt.Evaluate(material, [seek]).CanComplete);
        Equal(3, attempt.ActiveSeconds);
    }

    private static void CheckIn()
    {
        var day = LearningDay.Pin(
            Owner,
            Now,
            TimeZoneInfo.FindSystemTimeZoneById("America/New_York"),
            null
        );
        Equal(TimeSpan.FromHours(23), day.EndUtc - day.StartUtc);
        day.CheckIn(Now);
        day.CheckIn(Now.AddMinutes(1));
        Equal<DateTime?>(Now, day.CheckedInAt);
        Reject(() => day.CheckIn(day.EndUtc));
        Reject(() => LearningDay.Pin(Owner, Now, TimeZoneInfo.Utc, day));
        Equal(15, XpAward.Daily(day, 2, 2, false, Now)!.Points);
        Equal<XpAward?>(null, XpAward.Daily(day, 2, 2, true, Now));
    }

    private static void Preferences()
    {
        var learner = LearnerProfile.Onboard(Owner, new(2, 3, 480), Now);
        Reject(() => learner.Change(new(4, 3, 10)));
        Reject(() => learner.Change(new(3, 4, 10, "No/SuchZone")));
        Equal((byte)2, learner.CurrentLevel);
        Equal((short)480, learner.MinutesPerDay);
    }

    private static void Review()
    {
        var card = ReviewCard.ForSense(Owner, 1, Now);
        Equal(true, card.Review(RecallRating.Good, Now).DueXpEligible);
        Equal(
            false,
            card.Review(RecallRating.Easy, Now.AddMinutes(1)).DueXpEligible
        );
        Equal(false, card.Review(RecallRating.Again, card.DueAt).DueXpEligible);
        card.SetPaused(true);
        Reject(() => card.Review(RecallRating.Good, card.DueAt));
    }

    private static void Friends()
    {
        var a = Guid.Parse("ffffffff-0000-0000-0000-000000000001");
        var b = Guid.Parse("00000000-0000-0000-0000-000000000002");
        Equal(a, FriendPair.Between(b, a).LowId);
        var request = Friendship.Request(a, b, Now);
        Reject(() => request.Accept(a, Now));
        request.Accept(b, Now);
        var message = DirectMessage.Send(request, a, Guid.NewGuid(), "Hi", Now);
        Reject(() => message.MarkRead(request, a, Now));
        request.Block(b, Now);
        Reject(() => request.Unblock(a, Now));
        request.Unblock(b, Now);
        Reject(() => message.MarkRead(request, b, Now));
    }
}
