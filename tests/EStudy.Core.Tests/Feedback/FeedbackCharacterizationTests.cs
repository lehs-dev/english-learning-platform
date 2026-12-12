using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Feedback;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Feedback;

internal static class FeedbackCharacterizationTests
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
    private static readonly Guid LearnerId = Guid.Parse(
        "c881475e-e7ab-4268-af10-197713b85319"
    );
    private static readonly Guid CourseId = Guid.Parse(
        "0478610b-7387-48b5-af25-24c2b783418b"
    );
    private static readonly Guid VersionId = Guid.Parse(
        "1ac42d71-4034-4b89-96f6-e2620fdf4293"
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Feedback characterization",
            (
                "Report intake rechecks visibility after study-day and publication locks",
                PublicationRecheck
            ),
            (
                "Report replay returns the existing receipt without another write",
                Replay
            ),
            (
                "Reusing a report request key for different content rolls back",
                ConflictingReplay
            ),
            (
                "Report rate limit preserves the five-per-ten-minute boundary",
                RateLimit
            ),
            (
                "Report creation normalizes reason and commits audit with the report",
                CreateReport
            ),
            (
                "Changed account is rejected before acquiring learner locks",
                ChangedAccount
            )
        );

    private static ReportInput Input(Guid? key = null) =>
        new(
            LearnerId,
            key ?? Guid.NewGuid(),
            "  Course explanation is unclear.  "
        );

    private static async Task PublicationRecheck()
    {
        var scenario = new FeedbackScenario { WithdrawDuringLock = true };
        await UseCaseErrorAsync(404, "reports.not_found", () =>
            scenario.Service().ReportAsync(VersionId, false, Input(), default)
        );
        Equal(
            "begin,session,actor,stamp,learner,study-day,visible,publication,visible,dispose",
            string.Join(',', scenario.Events)
        );
        Equal(0, scenario.Commits);
        Equal(0, scenario.Writes);
    }

    private static async Task Replay()
    {
        var scenario = new FeedbackScenario();
        var input = Input();
        var payload = ReportIntakePayload.CreateForCourse(
            CourseId,
            input.RequestKey,
            input.Reason
        );
        scenario.Existing = new(
            Guid.NewGuid(),
            LearnerId,
            CourseId,
            VersionId,
            null,
            input.RequestKey,
            payload.PayloadHash,
            payload.Reason,
            Now.AddMinutes(-1)
        );
        var result = await scenario
            .Service()
            .ReportAsync(VersionId, false, input, default);
        Equal(scenario.Existing.Id, result.Id);
        Equal(0, scenario.Writes);
        Equal(0, scenario.Audits.Count);
        Equal(1, scenario.Commits);
        Equal(1, scenario.Disposals);
    }

    private static async Task ConflictingReplay()
    {
        var scenario = new FeedbackScenario();
        var input = Input();
        scenario.Existing = new(
            Guid.NewGuid(),
            LearnerId,
            CourseId,
            VersionId,
            null,
            input.RequestKey,
            new string('0', 64),
            "Other reason",
            Now.AddMinutes(-1)
        );
        await UseCaseErrorAsync(409, "reports.request_conflict", () =>
            scenario.Service().ReportAsync(VersionId, false, input, default)
        );
        Equal(0, scenario.Commits);
        Equal(1, scenario.Disposals);
        Equal(null, scenario.Added);
    }

    private static async Task RateLimit()
    {
        var scenario = new FeedbackScenario { Recent = 5 };
        await UseCaseErrorAsync(429, "reports.rate_limit", () =>
            scenario.Service().ReportAsync(VersionId, false, Input(), default)
        );
        Equal(Now.AddMinutes(-10), scenario.CountSince);
        Equal(0, scenario.Writes);
        Equal(0, scenario.Commits);
    }

    private static async Task CreateReport()
    {
        var scenario = new FeedbackScenario { Recent = 4 };
        var result = await scenario
            .Service()
            .ReportAsync(VersionId, false, Input(), default);
        Equal("Course explanation is unclear.", scenario.Added!.Reason);
        Equal(scenario.Added.Id, result.Id);
        Equal(1, scenario.Audits.Count);
        Equal("reports.intake", scenario.Audits[0].Action);
        Equal(result.Id, scenario.Audits[0].TargetId);
        Equal(1, scenario.Writes);
        Equal(1, scenario.Commits);
        Equal(
            true,
            scenario.Events.IndexOf("save") < scenario.Events.IndexOf("commit")
        );
    }

    private static async Task ChangedAccount()
    {
        var scenario = new FeedbackScenario();
        await UseCaseErrorAsync(409, "identity.account_changed", () =>
            scenario
                .Service()
                .ReportAsync(
                    VersionId,
                    false,
                    Input() with
                    {
                        ExpectedAccountId = Guid.NewGuid(),
                    },
                    default
                )
        );
        Equal(false, scenario.Events.Contains("study-day"));
        Equal(0, scenario.Commits);
        Equal(1, scenario.Disposals);
    }

    private sealed class FeedbackScenario
        : IReportRepository,
            IFeedbackReportQueries,
            IFeedbackUnitOfWork,
            IFeedbackIdentity,
            IIdentityAccess,
            ICourseRatingEligibility,
            ILearningProfileRepository
    {
        internal readonly List<string> Events = [];
        internal readonly List<FeedbackAuditEntry> Audits = [];
        internal ReportCase? Existing;
        internal ReportCase? Added;
        internal bool WithdrawDuringLock;
        internal int Recent;
        internal int Writes;
        internal int Commits;
        internal int Disposals;
        internal DateTimeOffset CountSince;
        private int visibilityReads;

        internal ReportIntakeService Service()
        {
            var clock = new TestClock(Now);
            var access = new FeedbackAccess(
                this,
                this,
                new(this),
                this,
                this,
                this,
                clock
            );
            return new(this, this, access, this, clock);
        }

        public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
        {
            Events.Add("begin");
            return Task.FromResult<IApplicationTransaction>(
                new Transaction(this)
            );
        }

        public Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct)
        {
            Equal(LearnerId, learnerId);
            Events.Add("study-day");
            return Task.CompletedTask;
        }

        public Task AcquirePublicationAsync(
            Guid courseId,
            PublicationLock mode,
            CancellationToken ct
        )
        {
            Equal(CourseId, courseId);
            Equal(PublicationLock.Shared, mode);
            Events.Add("publication");
            return Task.CompletedTask;
        }

        public void AddAudit(FeedbackAuditEntry entry) => Audits.Add(entry);

        public Task SaveAsync(CancellationToken ct)
        {
            Writes++;
            Events.Add("save");
            return Task.CompletedTask;
        }

        public Task<MfaSessionIdentity?> ReadSessionAsync()
        {
            Events.Add("session");
            return Task.FromResult<MfaSessionIdentity?>(
                new(LearnerId, Guid.NewGuid(), "stamp", Now.AddHours(1))
            );
        }

        public Task<bool> MatchesSecurityStampAsync(
            Guid userId,
            string stamp,
            CancellationToken ct
        )
        {
            Events.Add("stamp");
            return Task.FromResult(true);
        }

        public Task<bool> IsEligibleTeacherAsync(
            Guid userId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<FeedbackModeratorAccount?> FindModeratorAccountAsync(
            Guid userId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
        {
            Events.Add("actor");
            return Task.FromResult<Actor?>(
                new(userId, new HashSet<string>(), "Learner")
            );
        }

        public Task<bool> LoginAsync(
            string email,
            string password,
            bool rememberMe,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task LogoutAsync(CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<Guid?> ResolveVisibleCourseAsync(
            Guid versionId,
            CancellationToken ct
        )
        {
            Events.Add("visible");
            visibilityReads++;
            return Task.FromResult<Guid?>(
                WithdrawDuringLock && visibilityReads > 1 ? null : CourseId
            );
        }

        public Task<bool> HasActiveOrCompletedEnrollmentAsync(
            Guid userId,
            Guid courseId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<bool> CanUseLearnerProfileAsync(
            Guid userId,
            CancellationToken ct
        )
        {
            Events.Add("learner");
            return Task.FromResult(true);
        }

        public Task<LearningProfile?> FindAsync(
            Guid userId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) =>
            throw new NotSupportedException();

        public void Add(LearningProfile profile) =>
            throw new NotSupportedException();

        public Task<ReportCase?> FindReplayAsync(
            Guid reporterId,
            Guid requestKey,
            CancellationToken ct
        ) => Task.FromResult(Existing);

        public Task<int> CountRecentAsync(
            Guid reporterId,
            DateTimeOffset since,
            CancellationToken ct
        )
        {
            CountSince = since;
            return Task.FromResult(Recent);
        }

        public void Add(ReportCase report) => Added = report;

        public Task<ReportCase> LoadAsync(
            Guid reportId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<ReportMutationReplay?> FindMutationReplayAsync(
            Guid actorId,
            Guid requestKey,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public void AddMutationReceipt(
            Guid actorId,
            Guid requestKey,
            Guid reportId,
            string hash,
            Guid revision,
            DateTimeOffset now
        ) => throw new NotSupportedException();

        public Task<LearningRelationship?> FindDisputeRelationshipAsync(
            Guid targetId,
            Guid actorId,
            bool teacher,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<Guid> ReadCourseIdAsync(
            Guid versionId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<ReportPageSnapshot> ReadOwnReportsAsync(
            Guid reporterId,
            int page,
            int pageSize,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<ReportPageSnapshot> ReadQueueAsync(
            Guid moderatorId,
            int page,
            int pageSize,
            ModerationStage? stage,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<ReportCase?> FindScopedAsync(
            Guid moderatorId,
            Guid reportId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<bool> IsScopedAsync(
            Guid moderatorId,
            Guid reportId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<IReadOnlyList<Guid>> ReadCandidateIdsAsync(
            Guid courseId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        private sealed class Transaction(FeedbackScenario scenario)
            : IApplicationTransaction
        {
            public Task CommitAsync(CancellationToken ct)
            {
                scenario.Commits++;
                scenario.Events.Add("commit");
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync()
            {
                scenario.Disposals++;
                scenario.Events.Add("dispose");
                return ValueTask.CompletedTask;
            }
        }
    }
}
