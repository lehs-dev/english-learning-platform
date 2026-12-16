using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;

namespace EStudy.Core.Tests.Content;

internal sealed class InMemoryCourseAuthoring
    : ICourseRepository,
        IStudioCourseQueries,
        IUnitOfWork,
        ICourseOrderCommit,
        IEditorialReviewAuditWriter,
        ICoursePublications,
        IPrivilegedContentTransaction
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
    internal static readonly Guid AuthorId = Guid.Parse(
        "ab1b78e5-3550-46fe-9838-68b580206cf0"
    );
    internal static readonly Guid ReviewerId = Guid.Parse(
        "e13fbc4d-e0f6-405b-a678-fd9c363f31ad"
    );
    internal static readonly Guid PublisherId = Guid.Parse(
        "c2b4ce0f-f613-4d91-89c8-ceb015418e40"
    );
    internal static readonly Actor Author = new(
        AuthorId,
        new HashSet<string>
        {
            Permissions.Create,
            Permissions.ConfigureScoring,
        },
        "Teacher"
    );
    internal static readonly Actor Reviewer = new(
        ReviewerId,
        new HashSet<string>
        {
            Permissions.AdminAccess,
            Permissions.Approve,
            Permissions.Review,
        },
        "Admin"
    );
    internal static readonly Actor Publisher = new(
        PublisherId,
        new HashSet<string> { Permissions.AdminAccess, Permissions.Publish },
        "Admin"
    );

    internal readonly List<string> Events = [];
    internal readonly List<EditorialReviewAudit> Audits = [];
    internal readonly Dictionary<Guid, CourseVersion> Versions = [];
    internal readonly Dictionary<Guid, Guid> LinkedAccounts = [];
    internal readonly List<PublicationWindow> AddedPublications = [];
    internal readonly List<bool> ActiveWindowClosedAtSave = [];
    internal readonly TestClock Clock = new(Now);
    internal CourseVersion Course;
    internal Actor CurrentActor = Author;
    internal Guid? LastAuthorChecked;
    internal ActivePublication? Active;
    internal bool CanAuthor = true;
    internal int? LatestOwnedNumber = 1;
    internal int Saves;
    internal int ReorderSaves;
    internal Exception? SaveFailure;

    internal InMemoryCourseAuthoring()
    {
        Course = CourseVersion.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            AuthorId,
            "Course",
            ProficiencyLevel.A1,
            Guid.NewGuid(),
            createdAt: Now.AddDays(-4)
        );
        Course.AddLesson(
            Guid.NewGuid(),
            "Lesson",
            "Read the instruction.",
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            Guid.NewGuid()
        );
        Versions.Add(Course.Id, Course);
    }

    internal CourseDraftMutationService Mutations() =>
        new(this, this, this, this);

    internal CourseDraftService Drafts() =>
        new(this, this, this, Clock, this, Mutations(), new(Enabled: true));

    internal LessonContentService Content() => new(Mutations());

    internal CourseSubmissionService Submission() =>
        new(Mutations(), this, Clock);

    internal CourseScoringService Scoring() => new(Mutations(), this);

    internal EditorialDecisionService Decisions() =>
        new(this, this, Clock, this, this);

    internal CoursePublicationService Publications() =>
        new(this, this, Clock, this, this, this);

    internal void PrepareReview() =>
        Course.SubmitForReview(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now.AddDays(-3),
            AuthorId
        );

    internal void PreparePublished()
    {
        PrepareReview();
        Course.Approve(
            ReviewerId,
            Guid.NewGuid(),
            Now.AddDays(-2),
            Course.OpenReviewRequestId
        );
        Course.Publish(
            PublisherId,
            Now.AddDays(-1),
            Guid.NewGuid(),
            Course.ApprovedReviewRequestId
        );
        Active = new(
            PublicationWindow.Open(
                Guid.NewGuid(),
                Course,
                PublisherId,
                Now.AddDays(-1)
            ),
            Course.Number
        );
    }

    public async Task<T> ExecuteAsync<T>(
        Actor actor,
        string permission,
        Func<Actor, Task<T>> operation,
        CancellationToken ct
    )
    {
        Events.Add("security:" + permission);
        try
        {
            var result = await operation(CurrentActor);
            Events.Add("security-commit");
            return result;
        }
        catch
        {
            Events.Add("security-rollback");
            throw;
        }
    }

    public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct)
    {
        Events.Add("find-course");
        return Task.FromResult(Versions.GetValueOrDefault(id));
    }

    public Task<bool> CanAuthorAsync(
        CourseVersion version,
        Actor actor,
        CancellationToken ct
    )
    {
        Events.Add("author-access");
        LastAuthorChecked = actor.Id;
        return Task.FromResult(CanAuthor);
    }

    public Task RequireReadyMediaAsync(
        CourseVersion version,
        CancellationToken ct
    )
    {
        Events.Add("ready-media:" + version.Status);
        return Task.CompletedTask;
    }

    public Task<int?> FindLatestOwnedVersionNumberAsync(
        Guid courseId,
        Guid authorId,
        CancellationToken ct
    )
    {
        TestAssert.Equal(Course.CourseId, courseId);
        TestAssert.Equal(AuthorId, authorId);
        Events.Add("latest-owned-version");
        return Task.FromResult(LatestOwnedNumber);
    }

    public void Add(CourseVersion version)
    {
        Events.Add("add-version");
        Versions.Add(version.Id, version);
    }

    public Task<Guid?> FindLinkedAccountAsync(Guid userId, CancellationToken ct)
    {
        Events.Add("linked-account");
        return Task.FromResult(
            LinkedAccounts.TryGetValue(userId, out var linked)
                ? (Guid?)linked
                : null
        );
    }

    public Task CommitAsync(CancellationToken ct)
    {
        Events.Add("save");
        Saves++;
        ActiveWindowClosedAtSave.Add(Active?.Window.EndedAt.HasValue == true);
        if (SaveFailure is not null)
            throw SaveFailure;
        return Task.CompletedTask;
    }

    public Task CommitReorderAsync(Guid versionId, CancellationToken ct)
    {
        TestAssert.Equal(Course.Id, versionId);
        Events.Add("save-reorder");
        ReorderSaves++;
        return Task.CompletedTask;
    }

    public void Add(EditorialReviewAudit audit)
    {
        Events.Add("audit:" + audit.Action);
        Audits.Add(audit);
    }

    public Task<IReadOnlyList<CourseDto>> OwnAsync(
        Guid authorId,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlyList<CourseDto>>(
            Versions
                .Values.Where(version => version.AuthorId == authorId)
                .Select(CourseProjection.ToDto)
                .ToArray()
        );

    public Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CourseDto>>(
            Versions
                .Values.Where(version =>
                    version.Status == PublicationStatus.InReview
                )
                .Select(CourseProjection.ToDto)
                .ToArray()
        );

    public Task<Guid?> FindCourseIdAsync(Guid versionId, CancellationToken ct)
    {
        Events.Add("course-id");
        return Task.FromResult(
            Versions.TryGetValue(versionId, out var course)
                ? (Guid?)course.CourseId
                : null
        );
    }

    public Task<ActivePublication?> FindActiveAsync(
        Guid courseId,
        CancellationToken ct
    )
    {
        Events.Add("active-publication");
        return Task.FromResult(
            Active?.Window.CourseId == courseId ? Active : null
        );
    }

    public async Task<T> InTransactionAsync<T>(
        Guid courseId,
        PublicationLock mode,
        Func<Task<T>> operation,
        CancellationToken ct
    )
    {
        TestAssert.Equal(Course.CourseId, courseId);
        Events.Add("publication:" + mode);
        var result = await operation();
        Events.Add("publication-commit");
        return result;
    }

    public void Add(PublicationWindow window)
    {
        Events.Add("add-publication");
        AddedPublications.Add(window);
    }
}
