using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Core.Tests.Content;

internal sealed class InMemoryTeacherCourseScopes
    : ITeacherCourseScopeStore,
        ITeacherCourseScopeIdentity,
        ITeacherCourseScopeUnitOfWork,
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
        "b8a19572-934c-43d5-b70b-4b652c7c5d1d"
    );
    internal static readonly Guid TeacherId = Guid.Parse(
        "ed425f08-01c4-454f-b641-8a9a70a55b37"
    );
    internal static readonly Guid VersionId = Guid.Parse(
        "5102d4c2-2201-438b-a7b0-c3d584827ace"
    );
    internal static readonly Guid CourseId = Guid.Parse(
        "420ce0c7-b2ef-4b5d-b761-4067f3fb1692"
    );
    internal static readonly Guid AuthorId = Guid.Parse(
        "29ef5929-e32a-4ee3-b8c6-2de5eeab8650"
    );

    internal readonly TestClock Clock = new(Now);
    internal readonly List<string> Events = [];
    internal readonly HashSet<string> AdministratorGrants = new(
        AccountAuthorizationPolicy.ProtectedCapabilities.Append(
            Permissions.AssignTeachers
        ),
        StringComparer.Ordinal
    );
    internal readonly HashSet<UserManagementScope> AdministratorScopes =
    [
        UserManagementScope.AllTeachers,
    ];
    internal readonly HashSet<string> TeacherPermissions = new(
        StringComparer.Ordinal
    );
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
        new HashSet<string>(),
        "Teacher"
    );
    internal TeacherCourseScopeTarget? Target = new(
        VersionId,
        CourseId,
        AuthorId
    );
    internal TeacherCourseScope? Scope;
    internal TeacherOffering? Offering;
    internal List<TeacherCourseChoice> Courses = [];
    internal List<TeacherCourseScopeAudit> Audits = [];
    internal bool IsAdministratorsTeacher;
    internal bool HasTeacherLink = true;
    internal bool Eligible = true;
    internal bool CurrentStamp = true;
    internal bool ConflictingProvenance;
    internal bool SaveSucceeds = true;
    internal Exception? SaveFailure;
    internal Exception? CommitFailure;
    internal bool TransactionActive;
    internal int Commits;
    internal int Saves;
    internal long TeacherEpoch = 7;

    internal TeacherCourseScopeService Service() =>
        new(
            this,
            this,
            this,
            new AccountGovernanceAuthority(this, this, Clock),
            this,
            Clock
        );

    internal TeacherCourseScopeInput Change(
        bool authoring = true,
        bool guidance = true,
        bool analytics = false
    ) =>
        new(
            AdministratorId,
            TeacherId,
            Target?.VersionId ?? VersionId,
            Scope?.Revision,
            authoring,
            guidance,
            analytics,
            "reason"
        );

    internal void AddExistingScope(
        bool authoring = true,
        bool guidance = true,
        bool analytics = false,
        DateTimeOffset? changedAt = null
    ) =>
        Scope = new(
            TeacherId,
            CourseId,
            VersionId,
            AdministratorId,
            Guid.NewGuid(),
            authoring,
            guidance,
            analytics,
            changedAt ?? Now.AddDays(-1)
        );

    internal void AddOffering(bool open = true) =>
        Offering = new(
            Guid.NewGuid(),
            TeacherId,
            CourseId,
            Guid.NewGuid(),
            5,
            open,
            Now.AddDays(-2)
        );

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin-governance");
        TransactionActive = true;
        var originalScope = Copy(Scope);
        var originalOffering = Copy(Offering);
        var originalEpoch = TeacherEpoch;
        var originalAudits = Audits.ToList();
        return Task.FromResult<IApplicationTransaction>(
            new ScopeTransaction(
                () =>
                {
                    Events.Add("commit");
                    if (CommitFailure is not null)
                        throw CommitFailure;
                    Commits++;
                },
                () =>
                {
                    Events.Add("rollback");
                    Scope = originalScope;
                    Offering = originalOffering;
                    TeacherEpoch = originalEpoch;
                    Audits = originalAudits;
                },
                () =>
                {
                    Events.Add("dispose");
                    TransactionActive = false;
                }
            )
        );
    }

    public Task AcquireExclusivePublicationAsync(
        Guid courseId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(CourseId, courseId);
        Events.Add("publication-exclusive");
        return Task.CompletedTask;
    }

    public Task AdvanceAuthorizationEpochAsync(
        Guid teacherId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        Events.Add("advance-epoch");
        TeacherEpoch++;
        return Task.CompletedTask;
    }

    public void AddAudit(TeacherCourseScopeAudit audit)
    {
        Events.Add("audit:" + audit.Action);
        Audits.Add(audit);
    }

    public Task<bool> TrySaveAsync(CancellationToken ct)
    {
        Events.Add("save");
        Saves++;
        if (SaveFailure is not null)
            throw SaveFailure;
        return Task.FromResult(SaveSucceeds);
    }

    public Task<TeacherCourseScopeTarget?> FindTargetAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        Events.Add("target-version");
        return Task.FromResult(Target?.VersionId == versionId ? Target : null);
    }

    public Task<bool> HasConflictingProvenanceAsync(
        Guid courseId,
        Guid authorId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(CourseId, courseId);
        TestAssert.Equal(Target!.AuthorId, authorId);
        Events.Add("target-provenance");
        return Task.FromResult(ConflictingProvenance);
    }

    public Task<TeacherCourseScopeView?> ReadAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    )
    {
        Events.Add("read-scope");
        return Task.FromResult(
            Scope is { } scope
            && scope.TeacherId == teacherId
            && scope.CourseId == courseId
                ? new TeacherCourseScopeView(
                    scope.TeacherId,
                    scope.CourseId,
                    scope.AnchorVersionId,
                    scope.Revision,
                    scope.Authoring,
                    scope.Guidance,
                    scope.Analytics,
                    scope.ChangedAt
                )
                : null
        );
    }

    public Task<TeacherCourseScope?> LoadAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    )
    {
        Events.Add("load-scope");
        return Task.FromResult(
            Scope?.TeacherId == teacherId && Scope.CourseId == courseId
                ? Scope
                : null
        );
    }

    public void Add(TeacherCourseScope scope)
    {
        Events.Add("add-scope");
        Scope = scope;
    }

    public Task<TeacherOffering?> LoadOfferingAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    )
    {
        Events.Add("load-offering");
        return Task.FromResult(
            Offering?.TeacherId == teacherId && Offering.CourseId == courseId
                ? Offering
                : null
        );
    }

    public Task<IReadOnlyList<TeacherCourseChoice>> ReadGuidanceCoursesAsync(
        Guid teacherId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        Events.Add("guidance-courses");
        return Task.FromResult<IReadOnlyList<TeacherCourseChoice>>(Courses);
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

    public Task<bool> IsLinkedTeacherAsync(
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(AdministratorId, learnerId);
        TestAssert.Equal(TeacherId, teacherId);
        Events.Add("administrator-teacher-link");
        return Task.FromResult(IsAdministratorsTeacher);
    }

    public Task<bool> HasTeacherAccountLinkAsync(
        Guid teacherId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        Events.Add("teacher-account-link");
        return Task.FromResult(HasTeacherLink);
    }

    public Task<IReadOnlySet<string>> ReadPermissionsAsync(
        Guid teacherId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        Events.Add("teacher-permissions");
        return Task.FromResult<IReadOnlySet<string>>(TeacherPermissions);
    }

    public Task<bool> IsEligibleTeacherAsync(
        Guid teacherId,
        string permission,
        CancellationToken ct
    )
    {
        TestAssert.Equal(TeacherId, teacherId);
        Events.Add("eligible:" + permission);
        return Task.FromResult(Eligible);
    }

    public void RequireTransaction()
    {
        Events.Add("authority-transaction");
        TestAssert.Equal(true, TransactionActive);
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

    private static TeacherOffering? Copy(TeacherOffering? offering) =>
        offering is null
            ? null
            : new(
                offering.Id,
                offering.TeacherId,
                offering.CourseId,
                offering.Revision,
                offering.Capacity,
                offering.IsOpen,
                offering.CreatedAt
            );

    private static TeacherCourseScope? Copy(TeacherCourseScope? scope)
    {
        if (scope is null)
            return null;
        var hasScope = scope.Authoring || scope.Guidance || scope.Analytics;
        var copy = new TeacherCourseScope(
            scope.TeacherId,
            scope.CourseId,
            scope.AnchorVersionId,
            scope.ChangedBy,
            hasScope ? scope.Revision : Guid.NewGuid(),
            scope.Authoring || !hasScope,
            scope.Guidance,
            scope.Analytics,
            scope.ChangedAt
        );
        if (!hasScope)
            copy.Change(
                copy.Revision,
                scope.Revision,
                scope.ChangedBy,
                false,
                false,
                false,
                scope.ChangedAt
            );
        return copy;
    }

    private sealed class ScopeTransaction(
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
