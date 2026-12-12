using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Discussions;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;

namespace EStudy.Core.Tests.Discussions;

internal sealed class InMemoryDiscussions
    : IDiscussionCommentStore,
        IDiscussionReportStore,
        IDiscussionUnitOfWork,
        IDiscussionAccessStore,
        IDiscussionReadStore,
        ICoursePublications
{
    private readonly List<DiscussionCommentSnapshot> pendingComments = [];
    private readonly List<DiscussionReportSnapshot> pendingReports = [];
    private readonly List<DiscussionAuditEntry> pendingAudits = [];

    internal Guid CourseId { get; } = Guid.NewGuid();
    internal Dictionary<Guid, DiscussionCommentSnapshot> Comments { get; } = [];
    internal Dictionary<Guid, DiscussionReportSnapshot> Reports { get; } = [];
    internal Dictionary<Guid, string?> AuthorNames { get; } = [];
    internal List<DiscussionAuditEntry> Audits { get; } = [];
    internal List<string> Events { get; } = [];
    internal DiscussionCommentSnapshot? CompetingComment { get; set; }
    internal TestApplicationTransaction? ModerationTransaction
    {
        get;
        private set;
    }
    internal bool RejectSave { get; set; }
    internal int Writes { get; private set; }
    internal int AccessReads { get; private set; }
    internal int Resets { get; private set; }
    internal int PublicationCommits { get; private set; }
    internal int PublicationRollbacks { get; private set; }

    Task<DiscussionCommentSnapshot?> IDiscussionCommentStore.FindAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        Events.Add("comment.read");
        return Task.FromResult(Comments.GetValueOrDefault(id));
    }

    public Task<DiscussionCommentSnapshot?> FindScopedAsync(
        Guid versionId,
        Guid lessonId,
        Guid id,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult(
            Comments.GetValueOrDefault(id) is { } comment
            && comment.CourseVersionId == versionId
            && comment.LessonId == lessonId
                ? comment
                : null
        );

    public Task<bool> IsVisibleRootAsync(
        Guid versionId,
        Guid lessonId,
        Guid id,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult(
            Comments.GetValueOrDefault(id) is { } comment
                && comment.CourseVersionId == versionId
                && comment.LessonId == lessonId
                && comment.ParentId == null
                && comment.RemovedAt == null
        );

    public Task<bool> IsReportableAsync(
        Guid versionId,
        Guid lessonId,
        Guid id,
        Guid reporterId,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult(
            Comments.GetValueOrDefault(id) is { } comment
                && comment.CourseVersionId == versionId
                && comment.LessonId == lessonId
                && comment.AuthorId != reporterId
                && comment.RemovedAt == null
        );

    public void Add(DiscussionCommentSnapshot comment) =>
        pendingComments.Add(comment);

    public void Update(DiscussionCommentSnapshot comment, Guid expectedRevision)
    {
        if (Comments[comment.Id].Revision != expectedRevision)
            throw DiscussionErrors.Conflict();
        pendingComments.Add(comment);
    }

    Task<DiscussionReportSnapshot?> IDiscussionReportStore.FindAsync(
        Guid id,
        CancellationToken cancellationToken
    ) => Task.FromResult(Reports.GetValueOrDefault(id));

    public Task<bool> ExistsAsync(
        Guid commentId,
        Guid reporterId,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult(
            Reports.Values.Any(report =>
                report.CommentId == commentId && report.ReporterId == reporterId
            )
        );

    public void Add(DiscussionReportSnapshot report) =>
        pendingReports.Add(report);

    public void Update(DiscussionReportSnapshot report, Guid expectedRevision)
    {
        if (Reports[report.Id].Revision != expectedRevision)
            throw DiscussionErrors.Conflict();
        pendingReports.Add(report);
    }

    public Task<IApplicationTransaction> BeginModerationAsync(
        CancellationToken cancellationToken
    )
    {
        Events.Add("moderation.begin");
        ModerationTransaction = new TestApplicationTransaction(
            () => Events.Add("moderation.commit"),
            () =>
            {
                Events.Add("moderation.rollback");
                ClearPending();
            }
        );
        return Task.FromResult<IApplicationTransaction>(ModerationTransaction);
    }

    public void AddAudit(DiscussionAuditEntry entry) =>
        pendingAudits.Add(entry);

    public Task SaveNewAsync(CancellationToken cancellationToken)
    {
        Events.Add("write.new");
        if (CompetingComment is { } committed)
        {
            Comments[committed.Id] = committed;
            CompetingComment = null;
            throw new DuplicateDiscussionWriteException(
                new InvalidOperationException("Simulated unique-key conflict.")
            );
        }
        return SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (RejectSave)
            throw DiscussionErrors.Conflict();
        foreach (var comment in pendingComments)
            Comments[comment.Id] = comment;
        foreach (var report in pendingReports)
            Reports[report.Id] = report;
        Audits.AddRange(pendingAudits);
        ClearPending();
        Writes++;
        return Task.CompletedTask;
    }

    public void ResetAfterFailedWrite()
    {
        Resets++;
        Events.Add("reset");
        ClearPending();
    }

    public Task<Guid?> FindAuthoredCourseAsync(
        Guid teacherId,
        Guid versionId,
        Guid lessonId,
        CancellationToken cancellationToken
    ) => ReadAccess();

    public Task<Guid?> FindEnrolledCourseAsync(
        Guid learnerId,
        Guid versionId,
        Guid lessonId,
        CancellationToken cancellationToken
    ) => ReadAccess();

    private Task<Guid?> ReadAccess()
    {
        AccessReads++;
        Events.Add("access.read");
        return Task.FromResult<Guid?>(CourseId);
    }

    public async Task<T> InTransactionAsync<T>(
        Guid courseId,
        PublicationLock mode,
        Func<Task<T>> operation,
        CancellationToken cancellationToken
    )
    {
        TestAssert.Equal(CourseId, courseId);
        TestAssert.Equal(PublicationLock.Shared, mode);
        Events.Add("publication.begin");
        try
        {
            var result = await operation();
            PublicationCommits++;
            Events.Add("publication.commit");
            return result;
        }
        catch
        {
            PublicationRollbacks++;
            Events.Add("publication.rollback");
            ClearPending();
            throw;
        }
    }

    public Task<DiscussionThreadData> ReadThreadsAsync(
        Guid versionId,
        Guid lessonId,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    )
    {
        var scoped = Comments
            .Values.Where(comment =>
                comment.CourseVersionId == versionId
                && comment.LessonId == lessonId
            )
            .ToArray();
        var roots = scoped
            .Where(comment => comment.ParentId == null)
            .OrderByDescending(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .ToArray();
        var ids = roots
            .Take(pageSize)
            .Select(comment => comment.Id)
            .ToHashSet();
        var replies = scoped
            .Where(comment =>
                comment.ParentId is Guid parent && ids.Contains(parent)
            )
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .ToArray();
        return Task.FromResult(
            new DiscussionThreadData(roots, replies, AuthorNames)
        );
    }

    public Task<IReadOnlyList<DiscussionInboxItemDto>> ReadInboxAsync(
        Guid teacherId,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    ) => throw new NotSupportedException();

    public Task<
        IReadOnlyList<DiscussionModeratorDto>
    > ReadActiveModeratorsAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken
    ) => throw new NotSupportedException();

    public Task<IReadOnlyList<DiscussionReportItemDto>> ReadReportQueueAsync(
        DiscussionReportFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    ) => throw new NotSupportedException();

    public Task<Guid?> FindCourseIdAsync(
        Guid versionId,
        CancellationToken cancellationToken
    ) => throw new NotSupportedException();

    public Task<ActivePublication?> FindActiveAsync(
        Guid courseId,
        CancellationToken cancellationToken
    ) => throw new NotSupportedException();

    public void Add(PublicationWindow window) =>
        throw new NotSupportedException();

    private void ClearPending()
    {
        pendingComments.Clear();
        pendingReports.Clear();
        pendingAudits.Clear();
    }
}
