using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Identity;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Identity;

internal static class TeacherProfileCharacterizationTests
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
    private static readonly Guid TeacherId = Guid.Parse(
        "d8d82cea-1092-4a4a-87eb-a743334da84f"
    );
    private static readonly Guid ReviewerId = Guid.Parse(
        "0c761822-c397-41ef-9418-b059a46bc12b"
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Teacher profile characterization",
            (
                "Profile creation normalizes public fields and commits its audit",
                Create
            ),
            (
                "Profile edit rejects stale and mismatched creation revisions",
                Revision
            ),
            (
                "A teacher can withdraw a pending profile without publishing it",
                Withdraw
            ),
            (
                "Avatar upload rechecks current account after buffering",
                AvatarRecheck
            ),
            (
                "Avatar replacement saves before cleaning up the former image",
                AvatarReplacement
            ),
            (
                "Profile approval stages a snapshot and verifies the persisted transition",
                Approve
            ),
            (
                "A profile decision that did not persist rolls back",
                PersistedTransition
            )
        );

    private static TeacherProfileEdit Edit(Guid? revision = null) =>
        new(
            TeacherId,
            revision,
            "  Ms. Linh  ",
            "Introduction",
            "Speaking",
            "Experience",
            ["B1", "A1"],
            "Certificate"
        );

    private static async Task Create()
    {
        var scenario = new ProfileScenario();
        var result = await scenario.Editor().EditAsync(Edit(), default);
        Equal("Ms. Linh", result.DisplayName);
        Equal("A1,B1", string.Join(',', result.Levels));
        Equal("Draft", result.Status);
        Equal(false, result.Visible);
        Equal(1, scenario.Writes);
        Equal(1, scenario.Commits);
        Equal("teachers.profile.edit", scenario.Audits.Single());
    }

    private static async Task Revision()
    {
        var scenario = new ProfileScenario { Profile = Draft() };
        await UseCaseErrorAsync(409, "teacher_profile.conflict", () =>
            scenario.Editor().EditAsync(Edit(), default)
        );
        await UseCaseErrorAsync(409, "teacher_profile.conflict", () =>
            scenario.Editor().EditAsync(Edit(Guid.NewGuid()), default)
        );
        Equal(0, scenario.Writes);
        Equal(0, scenario.Commits);
    }

    private static async Task Withdraw()
    {
        var scenario = new ProfileScenario { Profile = Draft() };
        var pending = await scenario
            .Editor()
            .SubmitAsync(new(TeacherId, scenario.Profile.Revision), default);
        Equal("Pending", pending.Status);
        var withdrawn = await scenario
            .Editor()
            .HideAsync(new(TeacherId, pending.Revision), default);
        Equal("Draft", withdrawn.Status);
        Equal(null, scenario.Profile.VisibleEpoch);
        Equal(null, scenario.Profile.SubmittedAt);
        Equal(2, scenario.Commits);
    }

    private static async Task AvatarRecheck()
    {
        var scenario = new ProfileScenario
        {
            Profile = Draft(),
            SwitchAccountAfterThumbnail = true,
        };
        await UseCaseErrorAsync(409, "identity.account_changed", () =>
            scenario
                .Avatar()
                .ChangeAvatarAsync(
                    new(TeacherId, scenario.Profile.Revision),
                    new MemoryStream([1, 2]),
                    "image/png",
                    2,
                    default
                )
        );
        Equal(
            "session,thumbnail,begin,session,dispose",
            string.Join(',', scenario.Events)
        );
        Equal(0, scenario.AvatarWrites);
        Equal(0, scenario.Writes);
        Equal(0, scenario.Commits);
    }

    private static async Task AvatarReplacement()
    {
        var profile = Draft();
        var previous = Guid.NewGuid();
        profile.ChangeAvatar(profile.Revision, Guid.NewGuid(), previous);
        var scenario = new ProfileScenario { Profile = profile };
        var result = await scenario
            .Avatar()
            .ChangeAvatarAsync(
                new(TeacherId, profile.Revision),
                new MemoryStream([1, 2]),
                "image/png",
                2,
                default
            );
        Equal(true, result.HasAvatar);
        Equal(previous, scenario.RemovedAvatar);
        Equal(1, scenario.AvatarWrites);
        Equal(
            true,
            scenario.Events.IndexOf("save") < scenario.Events.IndexOf("cleanup")
        );
        Equal(1, scenario.Commits);
    }

    private static async Task Approve()
    {
        var scenario = ReviewScenario();
        var revision = scenario.Profile!.Revision;
        var result = await scenario
            .Reviewer()
            .DecideAsync(
                scenario.Profile.Id,
                new(
                    ReviewerId,
                    revision,
                    "Approve",
                    "Approved for publication"
                ),
                default
            );
        Equal("Approved", result.Status);
        Equal(scenario.Snapshot!.Id, result.Revision);
        Equal(scenario.Snapshot.Id, scenario.Profile.ApprovedSnapshotId);
        Equal(7L, scenario.Profile.VisibleEpoch);
        Equal(revision, scenario.TrackedExpectedRevision);
        Equal(1, scenario.Commits);
        Equal(
            true,
            scenario.Events.IndexOf("snapshot")
                < scenario.Events.IndexOf("save")
        );
        Equal(
            true,
            scenario.Events.IndexOf("save") < scenario.Events.IndexOf("reread")
        );
    }

    private static async Task PersistedTransition()
    {
        var scenario = ReviewScenario();
        scenario.ReturnStalePersistedState = true;
        await ThrowsAsync<InvalidOperationException>(() =>
            scenario
                .Reviewer()
                .DecideAsync(
                    scenario.Profile!.Id,
                    new(
                        ReviewerId,
                        scenario.Profile.Revision,
                        "Approve",
                        "Approved"
                    ),
                    default
                )
        );
        Equal(1, scenario.Writes);
        Equal(0, scenario.Commits);
        Equal(1, scenario.Disposals);
    }

    private static TeacherPublicProfile Draft()
    {
        var profile = new TeacherPublicProfile(
            Guid.NewGuid(),
            TeacherId,
            Guid.NewGuid()
        );
        profile.Edit(
            profile.Revision,
            Guid.NewGuid(),
            "Linh",
            "Introduction",
            "Speaking",
            "Experience",
            ["A1"]
        );
        return profile;
    }

    private static ProfileScenario ReviewScenario()
    {
        var profile = Draft();
        profile.Submit(profile.Revision, Guid.NewGuid(), Now.AddMinutes(-1));
        return new() { Profile = profile, SessionAccount = ReviewerId };
    }

    private sealed class ProfileScenario
        : ITeacherProfileRepository,
            ITeacherProfileQueries,
            ITeacherProfileUnitOfWork,
            ITeacherProfileIdentity,
            ITeacherProfileAvatars,
            IIdentityAccess
    {
        internal TeacherPublicProfile? Profile;
        internal TeacherProfileSnapshot? Snapshot;
        internal Guid SessionAccount = TeacherId;
        internal Guid? TrackedExpectedRevision;
        internal Guid? RemovedAvatar;
        internal bool SwitchAccountAfterThumbnail;
        internal bool ReturnStalePersistedState;
        internal int Writes;
        internal int Commits;
        internal int Disposals;
        internal int AvatarWrites;
        internal readonly List<string> Events = [];
        internal readonly List<string> Audits = [];
        private readonly TestClock clock = new(Now);
        public bool LocalDemoEnabled => true;

        // Local-demo reviewer access uses the current identity port; the
        // governance authority is deliberately unreachable in these scenarios.
        private TeacherProfileAccess Access() => new(this, null!, this, clock);

        internal TeacherProfileEditorService Editor() =>
            new(this, this, this, Access(), clock);

        internal TeacherProfileAvatarService Avatar() =>
            new(this, this, this, this, Access(), clock);

        internal TeacherProfileReviewService Reviewer() =>
            new(this, this, this, this, Access(), clock);

        public Task<TeacherPublicProfile?> FindOwnAsync(
            Guid teacherId,
            bool forUpdate,
            CancellationToken ct
        ) => Task.FromResult(Profile);

        public Task<TeacherPublicProfile> LoadAsync(
            Guid profileId,
            bool forUpdate,
            CancellationToken ct
        )
        {
            if (!forUpdate)
                Events.Add("reread");
            return Task.FromResult(
                !forUpdate && ReturnStalePersistedState
                    ? new TeacherPublicProfile(
                        profileId,
                        TeacherId,
                        Guid.NewGuid()
                    )
                    : Profile!
            );
        }

        public void Add(TeacherPublicProfile profile) => Profile = profile;

        public void AddDecisionSnapshot(
            TeacherPublicProfile profile,
            TeacherProfileSnapshot snapshot,
            Guid expectedRevision
        )
        {
            Snapshot = snapshot;
            TrackedExpectedRevision = expectedRevision;
            Events.Add("snapshot");
        }

        public Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(
            string? search,
            string? level,
            int page,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<PublicTeacherProfile?> FindPublicAsync(
            Guid profileId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<TeacherProfileSuggestions?> SuggestionsAsync(
            Guid teacherId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(
            Guid reviewerId,
            int page,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<TeacherPublicProfile?> FindReviewableAsync(
            Guid reviewerId,
            Guid profileId,
            bool pendingOnly,
            CancellationToken ct
        ) => Task.FromResult(Profile);

        public Task<bool> IsReviewableAsync(
            Guid reviewerId,
            Guid profileId,
            CancellationToken ct
        ) => Task.FromResult(reviewerId != TeacherId);

        public Task<TeacherProfileView> ViewAsync(
            TeacherPublicProfile profile,
            CancellationToken ct
        ) =>
            Task.FromResult(
                new TeacherProfileView(
                    profile.Id,
                    profile.Revision,
                    profile.Status.ToString(),
                    profile.DisplayName,
                    profile.Introduction,
                    profile.Specialties,
                    profile.Experience,
                    profile.Levels.Split(
                        '|',
                        StringSplitOptions.RemoveEmptyEntries
                    ),
                    profile.ReviewReason,
                    profile.VisibleEpoch.HasValue,
                    null,
                    profile.Qualifications,
                    profile.AvatarId.HasValue
                )
            );

        public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
        {
            Events.Add("begin");
            return Task.FromResult<IApplicationTransaction>(
                new Transaction(this)
            );
        }

        public void AddAudit(
            Guid actorId,
            string action,
            TeacherPublicProfile profile,
            DateTimeOffset at
        ) => Audits.Add(action);

        public Task<bool> TrySaveAsync(CancellationToken ct)
        {
            Writes++;
            Events.Add("save");
            return Task.FromResult(true);
        }

        public Task<MfaSessionIdentity?> ReadSessionAsync()
        {
            Events.Add("session");
            return Task.FromResult<MfaSessionIdentity?>(
                new(SessionAccount, Guid.NewGuid(), "stamp", Now.AddHours(1))
            );
        }

        public Task<bool> IsEligibleTeacherAsync(
            Guid teacherId,
            CancellationToken ct
        ) => Task.FromResult(true);

        public Task<bool> IsCurrentSessionAsync(
            Guid userId,
            string stamp,
            DateTimeOffset now,
            CancellationToken ct
        ) => Task.FromResult(true);

        public Task<long> ReadAuthorizationEpochAsync(
            Guid userId,
            CancellationToken ct
        ) => Task.FromResult(7L);

        public Task<byte[]> CreateThumbnailAsync(
            string? mime,
            long? length,
            Stream body,
            CancellationToken ct
        )
        {
            Events.Add("thumbnail");
            if (SwitchAccountAfterThumbnail)
                SessionAccount = ReviewerId;
            return Task.FromResult(new byte[] { 1, 2 });
        }

        public void Add(Guid avatarId, byte[] bytes) => AvatarWrites++;

        public Task RemoveUnreferencedAsync(Guid avatarId, CancellationToken ct)
        {
            RemovedAvatar = avatarId;
            Events.Add("cleanup");
            return Task.CompletedTask;
        }

        public Task<byte[]?> ReadAsync(Guid avatarId, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<Guid?> ReadApprovedIdAsync(
            TeacherPublicProfile profile,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<Guid?> ReadPublicIdAsync(
            Guid profileId,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<Actor?>(
                new(
                    userId,
                    new HashSet<string>
                    {
                        Permissions.AdminAccess,
                        Permissions.Review,
                        Permissions.TeacherApplicationReview,
                    },
                    "Admin"
                )
            );

        public Task<bool> LoginAsync(
            string email,
            string password,
            bool rememberMe,
            CancellationToken ct
        ) => throw new NotSupportedException();

        public Task LogoutAsync(CancellationToken ct) =>
            throw new NotSupportedException();

        private sealed class Transaction(ProfileScenario scenario)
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
