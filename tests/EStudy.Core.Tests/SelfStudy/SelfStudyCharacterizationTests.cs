using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.SelfStudy;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Common;
using EStudy.Domain.SelfStudy;

namespace EStudy.Core.Tests.SelfStudy;

internal static class SelfStudyCharacterizationTests
{
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );
    private static readonly Guid Learner = Guid.Parse(
        "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
    );
    private static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );

    internal static async Task<int> RunAsync()
    {
        (string Name, Func<Task> Run)[] cases =
        [
            (
                "Session snapshots and responses retain their original values",
                () => Sync(IsolatedCopies)
            ),
            (
                "Scoring distinguishes assisted answers and preserves review candidates",
                () => Sync(Scoring)
            ),
            (
                "Pause stores drafts, rejects answers and subtracts paused duration",
                () => Sync(PauseAndResume)
            ),
            (
                "Domain rejects stale revisions and changed idempotency payloads",
                () => Sync(RevisionAndIdempotency)
            ),
            (
                "Stored snapshot JSON restores private state without serializer annotations",
                () => Sync(SnapshotRoundtrip)
            ),
            (
                "Historical review request identifiers remain byte-for-byte stable",
                () => Sync(StableReviewIdentity)
            ),
            ("Test mode eligibility remains enforced by the domain", () =>
                Sync(TestEligibility)
            ),
            (
                "Application starts once and resumes the existing owned session",
                StartAndResume
            ),
            (
                "Application preserves request replay and maps conflicts to the public error contract",
                CommandReplay
            ),
            (
                "A failed write rolls back state and completion rewards",
                RollbackOnFailedWrite
            ),
            (
                "Session ownership is enforced through the application port",
                Ownership
            ),
            (
                "Test responses withhold grading feedback until completion",
                TestFeedback
            ),
        ];
        var failed = 0;
        foreach (var (name, run) in cases)
        {
            try
            {
                await run();
                Console.WriteLine($"PASS {name}");
            }
            catch (Exception error)
            {
                failed++;
                Console.Error.WriteLine($"FAIL {name}\n{error}");
            }
        }
        Console.WriteLine(
            $"Self-study characterization: {cases.Length - failed} passed, {failed} failed."
        );
        return failed == 0 ? 0 : 1;
    }

    private static StudyQuestion Choice(string id) =>
        new(
            id,
            "choice",
            "Choose A",
            ["A", "B"],
            "A",
            null,
            null,
            null,
            null,
            "Feedback",
            null,
            false,
            null,
            null,
            null,
            false
        );

    private static StudyQuestion Text(string id) =>
        new(
            id,
            "text",
            "Type hello",
            null,
            null,
            ["hello"],
            null,
            null,
            null,
            "Feedback",
            null,
            false,
            null,
            null,
            null,
            false
        );

    private static StudyActivityDefinition Activity(
        params StudyQuestion[] items
    ) =>
        new(
            "grammar/example",
            "grammar/example",
            "Grammar",
            "Example",
            "A1",
            "choice",
            1,
            items.Length == 0 ? [Choice("q1"), Text("q2")] : items
        );

    private static SelfStudySession Session() =>
        SelfStudySession.Start(Activity(), "Study", false, Now);

    private static void IsolatedCopies()
    {
        var activity = Activity();
        var session = SelfStudySession.Start(activity, "Study", false, Now);
        activity.Items[0].Options![0] = "changed";
        ThrowsDomain("academic.invalid", () =>
            session.Apply(new("finish", null, null, false, null), Now, null)
        );
        var response = StudySessionProjection.Project(session);
        var snapshot = session.Capture();
        var restored = SelfStudySession.Restore(snapshot);
        snapshot.Activity.Items[1].Accepted![0] = "changed";
        response.Items[0].Options![0] = "changed";
        Equal("hello", session.Capture().Activity.Items[1].Accepted![0]);
        Equal("hello", restored.Capture().Activity.Items[1].Accepted![0]);
        Equal("A", session.Capture().Activity.Items[0].Options![0]);
        session.Apply(new("answer", "q1", "A", false, null), Now, null);
        session.Apply(new("draft", "q2", "hel", false, null), Now, null);
        session.Apply(new("hint", "q2", null, false, null), Now, null);
        Equal(0, response.Answers.Count);
        Equal(0, response.Hints.Count);
        Equal(0, response.Drafts.Count);
    }

    private static void Scoring()
    {
        var session = Session();
        session.Apply(new("answer", "q1", "A", false, null), Now, null);
        session.Apply(new("hint", "q2", null, false, null), Now, null);
        session.Apply(new("answer", "q2", "hello", false, null), Now, null);
        session.Apply(
            new("finish", null, null, false, null),
            Now.AddMinutes(2),
            null
        );
        var score = session.Grade();
        Equal("Completed", session.Status);
        Equal(2, score.Answered);
        Equal(1, score.Earned);
        Equal(50, score.Percent);
        Equal(1, score.Assisted);
        Equal("q2", score.MissedIds.Single());
        Equal(120L, session.DurationUntil(session.CompletedAt!.Value));
    }

    private static void PauseAndResume()
    {
        var session = Session();
        session.Apply(
            new("pause", "q2", "hel", false, null),
            Now.AddSeconds(5),
            null
        );
        Equal("hel", session.Drafts["q2"]);
        ThrowsDomain("academic.session_paused", () =>
            session.Apply(
                new("answer", "q1", "A", false, null),
                Now.AddSeconds(6),
                null
            )
        );
        Equal(
            false,
            session
                .Apply(
                    new("pause", "q2", "changed", false, null),
                    Now.AddSeconds(7),
                    null
                )
                .Changed
        );
        session.Apply(
            new("resume", null, null, false, null),
            Now.AddSeconds(65),
            null
        );
        Equal(60_000L, session.PausedMilliseconds);
        Equal(10L, session.DurationUntil(Now.AddSeconds(70)));
    }

    private static void RevisionAndIdempotency()
    {
        var session = Session();
        var revision = session.Revision;
        var key = Guid.NewGuid();
        var action = new StudySessionAction(
            "draft",
            "q2",
            "hel",
            false,
            null,
            revision,
            key
        );
        Equal(true, session.Apply(action, Now, "same-payload").Changed);
        var acceptedRevision = session.Revision;
        Equal(
            false,
            session.Apply(action, Now.AddSeconds(1), "same-payload").Changed
        );
        Equal(acceptedRevision, session.Revision);
        ThrowsDomain("academic.request_changed", () =>
            session.Apply(action, Now, "different-payload")
        );
        ThrowsDomain("academic.session_changed", () =>
            session.Apply(
                action with
                {
                    RequestKey = Guid.NewGuid(),
                },
                Now,
                "same-payload"
            )
        );
    }

    private static void SnapshotRoundtrip()
    {
        var session = Session();
        session.Apply(
            new(
                "pause",
                "q2",
                "hel",
                false,
                null,
                session.Revision,
                Guid.NewGuid()
            ),
            Now.AddSeconds(5),
            "payload-fingerprint"
        );
        var encoded = JsonSerializer.Serialize(session.Capture(), Json);
        using var document = JsonDocument.Parse(encoded);
        string[] expected =
        [
            "id",
            "activity",
            "intent",
            "startedAt",
            "index",
            "status",
            "answers",
            "drafts",
            "hints",
            "completedAt",
            "pausedAt",
            "pausedMilliseconds",
            "isRetry",
            "revision",
            "lastRequestKey",
            "lastRequestFingerprint",
        ];
        Equal(
            string.Join(',', expected.Order()),
            string.Join(
                ',',
                document
                    .RootElement.EnumerateObject()
                    .Select(property => property.Name)
                    .Order()
            )
        );
        var restored = SelfStudySession.Restore(
            JsonSerializer.Deserialize<SelfStudySessionSnapshot>(encoded, Json)!
        );
        Equal(session.Id, restored.Id);
        Equal(session.Revision, restored.Revision);
        Equal(session.PausedAt, restored.PausedAt);
        Equal("hel", restored.Drafts["q2"]);
        Equal(session.LastRequestKey, restored.LastRequestKey);
        Equal("payload-fingerprint", restored.LastRequestFingerprint);
        restored.Apply(
            new("resume", null, null, false, null),
            Now.AddSeconds(65),
            null
        );
        Equal(60_000L, restored.PausedMilliseconds);
        // Captures own their dictionaries, so later domain commands cannot mutate a stored snapshot.
        var captured = restored.Capture();
        restored.Apply(
            new("draft", "q2", "hello", false, null),
            Now.AddSeconds(66),
            null
        );
        Equal("hel", captured.Drafts["q2"]);
    }

    private static void StableReviewIdentity() =>
        Equal(
            "ccb0a3a3c644c6cbf5e9d38d88266c0b",
            StudyReviewIdentity.RequestKey(
                Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"),
                "word-hello"
            )
        );

    private static void TestEligibility() =>
        ThrowsDomain("academic.invalid", () =>
            SelfStudySession.Start(
                Activity() with
                {
                    Mode = "copy",
                },
                "Test",
                false,
                Now
            )
        );

    private static (
        StudySessionService Service,
        InMemoryStudyEnvironment Environment,
        TestClock Clock
    ) Application(StudyActivityDefinition? activity = null)
    {
        var environment = new InMemoryStudyEnvironment(activity ?? Activity());
        var clock = new TestClock(Now);
        return (
            new(
                environment,
                environment,
                environment,
                environment,
                environment,
                clock
            ),
            environment,
            clock
        );
    }

    private static StartStudySessionRequest Start(string intent = "Study") =>
        new("grammar/example", "choice", intent, true, null, null);

    private static async Task StartAndResume()
    {
        var (service, environment, _) = Application();
        var first = await service.StartAsync(Learner, Start(), default);
        var resumed = await service.StartAsync(Learner, Start(), default);
        Equal(first.Id, resumed.Id);
        Equal(1, environment.Count);
        Equal(1, environment.ActivityReads);
        Equal(1, environment.CommittedTransactions);
    }

    private static async Task CommandReplay()
    {
        var (service, environment, _) = Application();
        var session = await service.StartAsync(Learner, Start(), default);
        var request = new UpdateStudySessionRequest(
            "draft",
            "q2",
            "hel",
            false,
            null,
            session.Revision,
            Guid.NewGuid()
        );
        var first = await service.UpdateAsync(
            Learner,
            session.Id,
            request,
            default
        );
        var replay = await service.UpdateAsync(
            Learner,
            session.Id,
            request,
            default
        );
        Equal(true, first.Changed);
        Equal(false, replay.Changed);
        Equal(first.Session.Revision, replay.Session.Revision);
        Equal(2, environment.CommittedTransactions);
        await ThrowsUseCase(409, "academic.request_changed", () =>
            service.UpdateAsync(
                Learner,
                session.Id,
                request with
                {
                    Value = "changed",
                },
                default
            )
        );
        await ThrowsUseCase(409, "academic.session_changed", () =>
            service.UpdateAsync(
                Learner,
                session.Id,
                request with
                {
                    RequestKey = Guid.NewGuid(),
                },
                default
            )
        );
    }

    private static async Task RollbackOnFailedWrite()
    {
        var (service, environment, _) = Application(Activity(Choice("q1")));
        var session = await service.StartAsync(Learner, Start("Test"), default);
        environment.FailSave = true;
        try
        {
            await service.UpdateAsync(
                Learner,
                session.Id,
                new(
                    "answer-next",
                    "q1",
                    "A",
                    false,
                    null,
                    session.Revision,
                    Guid.NewGuid()
                ),
                default
            );
            throw new InvalidOperationException(
                "Expected the injected write failure."
            );
        }
        catch (IOException) { }
        var stored = await environment.FindOwnedAsync(
            Learner,
            session.Id,
            default
        );
        Equal("InProgress", stored!.Status);
        Equal(0, stored.Answers.Count);
        Equal(0, environment.RewardGrants);
        Equal(1, environment.CommittedTransactions);
    }

    private static async Task Ownership()
    {
        var (service, _, _) = Application();
        var session = await service.StartAsync(Learner, Start(), default);
        await ThrowsUseCase(404, "academic.not_found", () =>
            service.UpdateAsync(
                Guid.NewGuid(),
                session.Id,
                new("draft", "q2", "hel", false, null),
                default
            )
        );
    }

    private static async Task TestFeedback()
    {
        var (service, _, _) = Application();
        var session = await service.StartAsync(Learner, Start("Test"), default);
        var first = await service.UpdateAsync(
            Learner,
            session.Id,
            new(
                "answer-next",
                "q1",
                "A",
                false,
                null,
                session.Revision,
                Guid.NewGuid()
            ),
            default
        );
        Equal("InProgress", first.Session.Status);
        Equal(null, first.Session.Answers["q1"].Correct);
        Equal(null, first.Session.Result.Percent);
        var finished = await service.UpdateAsync(
            Learner,
            session.Id,
            new(
                "answer-next",
                "q2",
                "hello",
                false,
                null,
                first.Session.Revision,
                Guid.NewGuid()
            ),
            default
        );
        Equal("Completed", finished.Session.Status);
        Equal(true, finished.Session.Answers["q1"].Correct);
        Equal(100, finished.Session.Result.Percent);
    }

    private static void ThrowsDomain(string code, Action action)
    {
        try
        {
            action();
        }
        catch (DomainException error)
        {
            Equal(code, error.Code);
            return;
        }
        throw new InvalidOperationException($"Expected domain error {code}.");
    }

    private static async Task ThrowsUseCase<T>(
        int status,
        string code,
        Func<Task<T>> action
    )
    {
        try
        {
            await action();
        }
        catch (UseCaseException error)
        {
            Equal(status, error.Status);
            Equal(code, error.Code);
            return;
        }
        throw new InvalidOperationException($"Expected use-case error {code}.");
    }

    private static Task Sync(Action action)
    {
        action();
        return Task.CompletedTask;
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException(
                $"Expected {expected}, got {actual}."
            );
    }
}
