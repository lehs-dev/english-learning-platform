using EStudy.Application.Discussions;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Discussions;

internal sealed class DiscussionTestContext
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
    internal static readonly Actor Learner = new(
        Guid.Parse("11111111-1111-1111-1111-111111111111"),
        new HashSet<string>(),
        "Learner"
    );
    internal static readonly Actor Teacher = new(
        Guid.Parse("22222222-2222-2222-2222-222222222222"),
        new HashSet<string> { Permissions.Create },
        "Teacher"
    );
    internal static readonly Actor Admin = new(
        Guid.Parse("33333333-3333-3333-3333-333333333333"),
        new HashSet<string> { Permissions.AdminAccess, Permissions.Review },
        "Admin"
    );

    internal DiscussionTestContext(Actor? current = null)
    {
        Identity = new TestIdentity(current ?? Learner);
        var clock = new TestClock(Now);
        var access = new DiscussionAccessService(Store, Identity);
        Comments = new(Store, Store, access, Store, Identity, clock);
        Reports = new(Store, Store, Store, access, Store, clock);
        Queries = new(Store, access, Identity, clock);
    }

    internal Guid VersionId { get; } = Guid.NewGuid();
    internal Guid LessonId { get; } = Guid.NewGuid();
    internal InMemoryDiscussions Store { get; } = new();
    internal TestIdentity Identity { get; }
    internal DiscussionCommentService Comments { get; }
    internal DiscussionReportService Reports { get; }
    internal DiscussionQueryService Queries { get; }

    internal DiscussionCommentSnapshot Comment(
        Guid? id = null,
        Actor? author = null,
        string text = "A question"
    )
    {
        var actor = author ?? Learner;
        return new(
            id ?? Guid.NewGuid(),
            VersionId,
            LessonId,
            actor.Id,
            actor.AccountKind,
            null,
            text,
            Now.AddMinutes(-1),
            null,
            null,
            Guid.NewGuid()
        );
    }

    internal DiscussionReportSnapshot Report(
        DiscussionCommentSnapshot comment,
        Guid? moderator = null
    ) =>
        new(
            Guid.NewGuid(),
            comment.Id,
            Teacher.Id,
            "A concern",
            Now.AddMinutes(-1),
            moderator,
            null,
            null,
            null,
            null,
            null,
            Guid.NewGuid()
        );
}
