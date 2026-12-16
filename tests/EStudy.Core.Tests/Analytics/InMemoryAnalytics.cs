using EStudy.Application.Analytics;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;

namespace EStudy.Core.Tests.Analytics;

internal sealed class InMemoryAnalytics
    : ITeacherAnalyticsStore,
        ITeacherAnalyticsUnitOfWork,
        IAdminAnalyticsQueries,
        ITeacherSessionIdentity,
        IAuthorizationContext,
        IGovernanceAuthorityStore,
        IGovernanceProofSource,
        IIdentityAccess
{
    internal static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );
    internal static readonly Guid AdministratorId = Guid.Parse(
        "d4176c05-b5d4-4799-8bd1-04fa56ee9955"
    );
    internal static readonly Guid TeacherId = Guid.Parse(
        "d5cc021e-c1a2-4aac-9e8d-286fb5145cce"
    );
    internal static readonly Guid VersionId = Guid.Parse(
        "00bc67ba-b36f-405f-9d24-af1d978d416f"
    );
    internal static readonly Guid CourseId = Guid.Parse(
        "b2423584-f0bb-4395-a1ca-c9b29504b138"
    );

    internal readonly List<string> Events = [];
    internal readonly TestClock Clock = new(Now);
    internal readonly HashSet<string> AdministratorGrants = new(
        AccountAuthorizationPolicy.ProtectedCapabilities.Concat([
            Permissions.ReadTeacherAnalytics,
            Permissions.ReadAnalytics,
        ]),
        StringComparer.Ordinal
    );
    internal readonly HashSet<UserManagementScope> AdministratorScopes =
    [
        UserManagementScope.AllLearners,
        UserManagementScope.AllTeachers,
    ];
    internal GovernanceSessionProof Proof = new(
        AdministratorId,
        Guid.NewGuid(),
        "admin-stamp",
        3,
        Now.AddHours(-1),
        Now.AddHours(1),
        Now
    );
    internal MfaSessionIdentity? Session = new(
        TeacherId,
        Guid.NewGuid(),
        "teacher-stamp",
        Now.AddHours(1)
    );
    internal Actor? TeacherActor = new(
        TeacherId,
        new HashSet<string> { Permissions.ReadTeacherAnalytics },
        "Teacher"
    );
    internal bool CurrentStamp = true;
    internal bool EligibleTeacher = true;
    internal bool TransactionActive;
    internal bool ScopedAfterLock = true;
    internal bool PublishedAfterLock = true;
    internal Guid? ScopedCourse = CourseId;
    internal Guid? PublishedCourse = CourseId;
    internal List<TeacherAnalyticsVersion> Versions = [];
    internal TeacherAnalyticsSeal? Seal;
    internal List<TeacherAnalyticsAudit> Audits = [];
    internal AnalyticsCounts Counts = new(12, 8, 6, 15, 4, 5);
    internal AnalyticsSlice? LastSlice;
    internal AdminAnalyticsWindow? LastWindow;
    internal Exception? SaveFailure;
    internal Exception? QueryFailure;
    internal int Offset;
    internal int Limit;
    internal int Commits;
    internal int Saves;

    internal TeacherAnalyticsService Teacher() =>
        new(this, this, this, this, Authority(), this, Clock);

    internal AdminAnalyticsService Administrator() =>
        new(this, this, Authority(), Clock);

    private AccountGovernanceAuthority Authority() => new(this, this, Clock);

    internal SealAnalyticsInput SealInput() =>
        new(AdministratorId, VersionId, 2026, 11, "release cohort");

    internal void AddExistingSeal(
        decimal? completion = 66.67m,
        decimal? error = 26.67m
    ) =>
        Seal = new(
            VersionId,
            new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero),
            Now.AddDays(-1),
            AdministratorId,
            completion,
            error
        );

    public bool IsDevelopment => false;

    public Task<bool> IsGovernanceInitializedAsync(CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin-governance");
        TransactionActive = true;
        var previousSeal = Seal;
        var previousAudits = Audits.ToList();
        return Task.FromResult<IApplicationTransaction>(
            new AnalyticsTransaction(
                () =>
                {
                    Events.Add("commit");
                    Commits++;
                },
                () =>
                {
                    Events.Add("rollback");
                    Seal = previousSeal;
                    Audits = previousAudits;
                },
                () =>
                {
                    Events.Add("dispose");
                    TransactionActive = false;
                }
            )
        );
    }

    public Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    )
    {
        TestAssert.Equal(CourseId, courseId);
        Events.Add("publication:" + mode);
        return Task.CompletedTask;
    }

    public void AddAudit(TeacherAnalyticsAudit audit)
    {
        Events.Add("audit");
        Audits.Add(audit);
    }

    public Task SaveAsync(CancellationToken ct)
    {
        Events.Add("save");
        Saves++;
        if (SaveFailure is not null)
            throw SaveFailure;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<TeacherAnalyticsVersion>> ReadVersionsAsync(
        Guid teacherId,
        int offset,
        int limit,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        Events.Add("versions");
        Offset = offset;
        Limit = limit;
        return Task.FromResult<IReadOnlyList<TeacherAnalyticsVersion>>(
            Versions.Skip(offset).Take(limit).ToArray()
        );
    }

    public Task<Guid?> FindScopedCourseAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        TestAssert.Equal(VersionId, versionId);
        Events.Add("scoped-course");
        return Task.FromResult(ScopedCourse);
    }

    public Task<Guid?> FindPublishedCourseAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(VersionId, versionId);
        Events.Add("published-course");
        return Task.FromResult(PublishedCourse);
    }

    public Task<bool> IsScopedVersionAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        TestAssert.Equal(VersionId, versionId);
        Events.Add("recheck-scoped");
        return Task.FromResult(ScopedAfterLock);
    }

    public Task<bool> IsPublishedVersionAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(VersionId, versionId);
        Events.Add("recheck-published");
        return Task.FromResult(PublishedAfterLock);
    }

    public Task<TeacherAnalyticsSeal?> ReadSealAsync(
        AnalyticsSlice slice,
        CancellationToken ct
    )
    {
        Events.Add("read-seal");
        LastSlice = slice;
        return Task.FromResult(
            Seal?.CourseVersionId == slice.CourseVersionId
            && Seal.PeriodStartUtc == slice.PeriodStartUtc
                ? Seal
                : null
        );
    }

    public Task<AnalyticsCounts> ReadCountsAsync(
        AnalyticsSlice slice,
        CancellationToken ct
    )
    {
        Events.Add("cohort-counts");
        LastSlice = slice;
        return Task.FromResult(Counts);
    }

    public void AddSeal(TeacherAnalyticsSeal seal)
    {
        Events.Add("add-seal");
        Seal = seal;
    }

    public Task<AdminAnalyticsResult> ReadAsync(
        AdminAnalyticsWindow window,
        CancellationToken ct
    )
    {
        Events.Add("administrator-counts");
        LastWindow = window;
        if (QueryFailure is not null)
            throw QueryFailure;
        return Task.FromResult(
            new AdminAnalyticsResult(window.FromUtc, window.ToUtc, 7, 11)
        );
    }

    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct)
    {
        Events.Add("teacher-ticket");
        return Task.FromResult(Session);
    }

    public Task<bool> HasCurrentSecurityStampAsync(
        Guid userId,
        string stamp,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, userId);
        TestAssert.Equal("teacher-stamp", stamp);
        Events.Add("teacher-stamp");
        return Task.FromResult(CurrentStamp);
    }

    public Task<bool> IsEligibleTeacherAsync(
        Guid teacherId,
        string permission,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        TestAssert.Equal(Permissions.ReadTeacherAnalytics, permission);
        Events.Add("teacher-eligibility");
        return Task.FromResult(EligibleTeacher);
    }

    public void RequireTransaction()
    {
        TestAssert.Equal(true, TransactionActive);
        Events.Add("authority-transaction");
    }

    public Task<GovernanceSessionProof?> ReadCurrentAsync(CancellationToken ct)
    {
        Events.Add("administrator-proof");
        return Task.FromResult<GovernanceSessionProof?>(Proof);
    }

    public Task<GovernanceAuthorityAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Task.FromResult<GovernanceAuthorityAccount?>(
            new(
                userId,
                true,
                "admin-stamp",
                true,
                "Admin",
                "Active",
                Now.AddDays(-1),
                false,
                false,
                null,
                3,
                AdministratorScopes
            )
        );

    public Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult<IReadOnlySet<string>>(AdministratorGrants);

    public Task<
        IReadOnlyList<GovernanceAuthorityAccount>
    > ReadAdministratorCandidatesAsync(CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
    {
        Events.Add("teacher-actor");
        return Task.FromResult(
            TeacherActor?.Id == userId ? TeacherActor : null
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

    private sealed class AnalyticsTransaction(
        Action commit,
        Action rollback,
        Action dispose
    ) : IApplicationTransaction
    {
        private bool committed;

        public Task CommitAsync(CancellationToken ct)
        {
            commit();
            committed = true;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            if (!committed)
                rollback();
            dispose();
            return ValueTask.CompletedTask;
        }
    }
}
