using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Learning;

namespace EStudy.Core.Tests.Learning;

internal sealed class TeacherGuidanceTestContext
    : ITeacherGuidanceIdentity,
        ITeacherGuidanceUnitOfWork,
        IIdentityAccess,
        ILearningProfileRepository
{
    internal static readonly Guid TeacherId = Guid.Parse(
        "21212121-2121-2121-2121-212121212121"
    );
    internal static readonly Guid LearnerId = Guid.Parse(
        "22222222-2222-2222-2222-222222222222"
    );
    internal static readonly Guid CourseId = Guid.Parse(
        "23232323-2323-2323-2323-232323232323"
    );
    internal static readonly Guid VersionId = Guid.Parse(
        "24242424-2424-2424-2424-242424242424"
    );
    internal static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );
    internal Actor Current { get; set; } =
        new(
            TeacherId,
            new HashSet<string>
            {
                Permissions.ManageOwnTeacherOffering,
                Permissions.ManageOwnTeacherRelationships,
                Permissions.ManageScopedTeacherAssignments,
                Permissions.ReadScopedTeacherProgress,
            },
            "Teacher"
        );
    internal bool Expired { get; set; }
    internal bool Eligible { get; set; } = true;
    internal bool StampMatches { get; set; } = true;
    internal bool SaveAccepted { get; set; } = true;
    internal bool HasOnboarding { get; set; } = true;
    internal List<string> Events { get; } = [];
    internal List<(
        string Action,
        Guid Target,
        Guid Revision,
        object Details
    )> Audits { get; } = [];
    internal int Saves { get; private set; }
    internal int Commits { get; private set; }
    internal TestApplicationTransaction? Transaction { get; private set; }
    internal TeacherGuidanceAccess Access =>
        new(this, this, new(this), new TestClock(Now));

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("security");
        Transaction = new(
            () =>
            {
                Events.Add("commit");
                Commits++;
            },
            () => Events.Add("rollback")
        );
        return Task.FromResult<IApplicationTransaction>(Transaction);
    }

    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct)
    {
        Events.Add("ticket");
        return Task.FromResult<MfaSessionIdentity?>(
            new(
                Current.Id,
                Guid.NewGuid(),
                "stamp",
                Expired ? Now : Now.AddHours(1)
            )
        );
    }

    public Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
    {
        Events.Add("authority");
        return Task.FromResult<Actor?>(Current.Id == userId ? Current : null);
    }

    public Task<bool> MatchesSecurityStampAsync(
        Guid userId,
        string stamp,
        CancellationToken ct
    )
    {
        Events.Add("stamp");
        return Task.FromResult(StampMatches);
    }

    public Task<bool> IsEligibleTeacherAsync(
        Guid teacherId,
        string permission,
        CancellationToken ct
    )
    {
        Events.Add("permission:" + permission);
        return Task.FromResult(Eligible);
    }

    public Task<long> ReadAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(3L);

    public Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct)
    {
        Events.Add("study-day");
        return Task.CompletedTask;
    }

    public Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    )
    {
        Events.Add("publication:" + mode);
        return Task.CompletedTask;
    }

    public void AddAudit(
        Guid? actorId,
        string action,
        string targetType,
        Guid targetId,
        Guid revision,
        object details,
        DateTimeOffset now
    ) => Audits.Add((action, targetId, revision, details));

    public Task<bool> TrySaveAsync(CancellationToken ct)
    {
        Events.Add("save");
        Saves++;
        return Task.FromResult(SaveAccepted);
    }

    public Task<bool> LoginAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task LogoutAsync(CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<LearningProfile?> FindAsync(
        Guid userId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(HasOnboarding);

    public Task<bool> CanUseLearnerProfileAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(true);

    public void Add(LearningProfile profile) =>
        throw new NotSupportedException();

    internal static TeacherOffering Offering() =>
        new(
            Guid.NewGuid(),
            TeacherId,
            CourseId,
            Guid.NewGuid(),
            5,
            true,
            Now.AddDays(-2)
        );

    internal static LearningRelationship Relationship(TeacherOffering offering)
    {
        var enrollment = Enrollment.Create(
            Guid.NewGuid(),
            LearnerId,
            VersionId,
            Guid.NewGuid(),
            Now.AddDays(-2)
        );
        return new(
            Guid.NewGuid(),
            offering,
            enrollment,
            offering.Revision,
            Guid.NewGuid(),
            "Learner alias",
            "Teacher",
            3,
            3,
            Now.AddDays(-1)
        );
    }
}
