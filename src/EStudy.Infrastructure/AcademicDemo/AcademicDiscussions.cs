using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicDiscussions(
    StudyDbContext db,
    ICoursePublications publications,
    IIdentityAccess identity,
    TimeProvider clock
)
{
    private const int PageSize = 15;

    private IQueryable<AcademicDiscussionComment> Comments =>
        db.Set<AcademicDiscussionComment>();
    private IQueryable<AcademicDiscussionReport> Reports =>
        db.Set<AcademicDiscussionReport>();

    public async Task<object> ThreadsAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        int page,
        CancellationToken ct
    )
    {
        await RequireAccessAsync(actor, versionId, lessonId, ct);
        page = Math.Clamp(page, 1, 1000);
        var scoped = ScopedComments(versionId, lessonId).AsNoTracking();
        var roots = await scoped
            .Where(comment => comment.ParentId == null)
            .OrderByDescending(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize + 1)
            .ToArrayAsync(ct);
        var rootIds = roots
            .Take(PageSize)
            .Select(comment => comment.Id)
            .ToArray();
        var replies = await scoped
            .Where(comment =>
                comment.ParentId.HasValue
                && rootIds.Contains(comment.ParentId.Value)
            )
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .ToArrayAsync(ct);
        var authorIds = roots
            .Concat(replies)
            .Select(comment => comment.AuthorId)
            .Distinct()
            .ToArray();
        var names = await db
            .AccountStates.AsNoTracking()
            .Where(account => authorIds.Contains(account.UserId))
            .ToDictionaryAsync(
                account => account.UserId,
                account => account.DisplayName,
                ct
            );
        var grouped = replies.ToLookup(reply => reply.ParentId);
        return new
        {
            page,
            hasMore = roots.Length > PageSize,
            canModerate = CanModerate(actor),
            items = roots
                .Take(PageSize)
                .Select(root => new
                {
                    comment = Project(root, actor.Id, names),
                    replies = grouped[root.Id]
                        .Select(reply => Project(reply, actor.Id, names)),
                }),
        };
    }

    public async Task AddAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        NewComment input,
        CancellationToken ct
    )
    {
        var text = Required(input.Text, 2000);
        if (input.RequestId == Guid.Empty)
            throw AcademicStudy.Invalid("Thiếu mã yêu cầu bình luận.");
        var courseId = await RequireAccessAsync(actor, versionId, lessonId, ct);
        try
        {
            await publications.InTransactionAsync(
                courseId,
                PublicationLock.Shared,
                async () =>
                {
                    await RequireAccessAsync(actor, versionId, lessonId, ct);
                    var earlier = await Comments
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            comment => comment.Id == input.RequestId,
                            ct
                        );
                    if (earlier is not null)
                    {
                        CheckReplay(
                            earlier,
                            actor,
                            versionId,
                            lessonId,
                            input,
                            text
                        );
                        return true;
                    }
                    if (
                        input.ParentId is Guid parent
                        && !await ScopedComments(versionId, lessonId)
                            .AnyAsync(
                                comment =>
                                    comment.Id == parent
                                    && comment.ParentId == null
                                    && comment.RemovedAt == null,
                                ct
                            )
                    )
                        throw AcademicStudy.Missing();
                    db.Set<AcademicDiscussionComment>()
                        .Add(
                            new()
                            {
                                Id = input.RequestId,
                                CourseVersionId = versionId,
                                LessonId = lessonId,
                                AuthorId = actor.Id,
                                AuthorKind = actor.AccountKind,
                                ParentId = input.ParentId,
                                Text = text,
                                CreatedAt = clock.GetUtcNow(),
                                Revision = Guid.NewGuid(),
                            }
                        );
                    await db.SaveChangesAsync(ct);
                    return true;
                },
                ct
            );
        }
        catch (DbUpdateException error) when (Duplicate(error))
        {
            db.ChangeTracker.Clear();
            var committed = await Comments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    comment => comment.Id == input.RequestId,
                    ct
                );
            if (committed is null)
                throw Conflict();
            CheckReplay(committed, actor, versionId, lessonId, input, text);
        }
    }

    public async Task ChangeAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid id,
        CommentChange input,
        CancellationToken ct
    )
    {
        var text = input.Remove ? "" : Required(input.Text, 2000);
        var courseId = await RequireAccessAsync(actor, versionId, lessonId, ct);
        await publications.InTransactionAsync(
            courseId,
            PublicationLock.Shared,
            async () =>
            {
                await RequireAccessAsync(actor, versionId, lessonId, ct);
                var row = await ScopedComments(versionId, lessonId)
                    .SingleOrDefaultAsync(
                        comment =>
                            comment.Id == id && comment.AuthorId == actor.Id,
                        ct
                    )
                    ?? throw AcademicStudy.Missing();
                if (row.Revision != input.Revision || row.RemovedAt.HasValue)
                    throw Conflict();
                var at = clock.GetUtcNow();
                row.EditedAt = at;
                row.Revision = Guid.NewGuid();
                if (input.Remove)
                    row.RemovedAt = at;
                else
                    row.Text = text;
                await SaveAsync(ct);
                return true;
            },
            ct
        );
    }

    public async Task HideAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid id,
        CommentModeration input,
        CancellationToken ct
    )
    {
        if (!CanModerate(actor))
            throw new UseCaseException(
                403,
                "academic.moderation_forbidden",
                "Bạn không có quyền ẩn bình luận."
            );
        var reason = Required(input.Reason, 500);
        var courseId = await RequireAccessAsync(actor, versionId, lessonId, ct);
        await publications.InTransactionAsync(
            courseId,
            PublicationLock.Shared,
            async () =>
            {
                var current = await identity.GetActorAsync(actor.Id, ct);
                if (current is null || !CanModerate(current))
                    throw new UseCaseException(
                        403,
                        "academic.moderation_forbidden",
                        "Bạn không có quyền ẩn bình luận."
                    );
                await RequireAccessAsync(current, versionId, lessonId, ct);
                var row = await ScopedComments(versionId, lessonId)
                    .SingleOrDefaultAsync(
                        comment =>
                            comment.Id == id && comment.AuthorId != actor.Id,
                        ct
                    )
                    ?? throw AcademicStudy.Missing();
                if (row.Revision != input.Revision || row.RemovedAt.HasValue)
                    throw Conflict();
                var at = clock.GetUtcNow();
                Hide(row, at);
                db.Set<GovernanceAuditLog>()
                    .Add(
                        new(
                            actor.Id,
                            "discussions.hide",
                            "DiscussionComment",
                            row.Id,
                            at,
                            input.Revision,
                            new
                            {
                                reason,
                                visibleBefore = true,
                                visibleAfter = false,
                            }
                        )
                    );
                await SaveAsync(ct);
                return true;
            },
            ct
        );
    }

    public async Task<object> InboxAsync(
        Actor actor,
        int page,
        CancellationToken ct
    )
    {
        if (actor.AccountKind != "Teacher")
            throw AcademicStudy.Missing();
        page = Math.Clamp(page, 1, 1000);
        var items = await (
            from comment in Comments.AsNoTracking()
            join version in db.CourseVersions.AsNoTracking()
                on comment.CourseVersionId equals version.Id
            join lesson in db.Set<Lesson>().AsNoTracking()
                on comment.LessonId equals lesson.Id
            where
                version.AuthorId == actor.Id
                && version.Status == PublicationStatus.Published
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id)
                && comment.ParentId == null
                && comment.AuthorKind == "Learner"
                && comment.RemovedAt == null
                && !Comments.Any(reply =>
                    reply.ParentId == comment.Id
                    && reply.AuthorId == actor.Id
                    && reply.RemovedAt == null
                )
            orderby comment.CreatedAt descending, comment.Id
            select new
            {
                comment.Id,
                comment.CourseVersionId,
                comment.LessonId,
                courseTitle = version.Title,
                lessonTitle = lesson.Title,
                comment.Text,
                comment.CreatedAt,
            }
        )
            .Skip((page - 1) * PageSize)
            .Take(PageSize + 1)
            .ToArrayAsync(ct);
        return new
        {
            page,
            hasMore = items.Length > PageSize,
            items = items.Take(PageSize),
        };
    }

    public async Task ReportAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid id,
        NewReport input,
        CancellationToken ct
    )
    {
        var reason = Required(input.Reason, 500);
        if (input.RequestId == Guid.Empty)
            throw AcademicStudy.Invalid("Thiếu mã yêu cầu báo cáo.");
        var courseId = await RequireAccessAsync(actor, versionId, lessonId, ct);
        try
        {
            await publications.InTransactionAsync(
                courseId,
                PublicationLock.Shared,
                async () =>
                {
                    await RequireAccessAsync(actor, versionId, lessonId, ct);
                    if (
                        !await ScopedComments(versionId, lessonId)
                            .AnyAsync(
                                comment =>
                                    comment.Id == id
                                    && comment.AuthorId != actor.Id
                                    && comment.RemovedAt == null,
                                ct
                            )
                    )
                        throw AcademicStudy.Missing();
                    if (
                        await Reports.AnyAsync(
                            report =>
                                report.CommentId == id
                                && report.ReporterId == actor.Id,
                            ct
                        )
                    )
                        return true;
                    var now = clock.GetUtcNow();
                    db.Set<AcademicDiscussionReport>()
                        .Add(
                            new()
                            {
                                Id = input.RequestId,
                                CommentId = id,
                                ReporterId = actor.Id,
                                Reason = reason,
                                CreatedAt = now,
                                Revision = Guid.NewGuid(),
                            }
                        );
                    db.Set<GovernanceAuditLog>()
                        .Add(
                            new(
                                actor.Id,
                                "discussions.report",
                                "DiscussionComment",
                                id,
                                now,
                                input.RequestId,
                                new { reason }
                            )
                        );
                    await db.SaveChangesAsync(ct);
                    return true;
                },
                ct
            );
        }
        catch (DbUpdateException error) when (Duplicate(error))
        {
            db.ChangeTracker.Clear();
            if (
                !await Reports.AnyAsync(
                    report =>
                        report.CommentId == id && report.ReporterId == actor.Id,
                    ct
                )
            )
                throw Conflict();
        }
    }

    public async Task<object> ModeratorsAsync(Actor admin, CancellationToken ct)
    {
        var current = await RequireModeratorAsync(admin.Id, ct);
        var now = clock.GetUtcNow();
        var activeAdmins = await (
            from state in db.AccountStates.AsNoTracking()
            join user in db.Users.AsNoTracking() on state.UserId equals user.Id
            where
                state.AccountKind == "Admin"
                && state.ActivationState == "Active"
                && !state.IsSuspended
                && user.EmailConfirmed
                && (
                    !user.LockoutEnabled
                    || user.LockoutEnd == null
                    || user.LockoutEnd <= now
                )
            orderby state.DisplayName, state.UserId
            select new { id = state.UserId, name = state.DisplayName }
        ).ToArrayAsync(ct);
        var eligible = new List<object>();
        foreach (var candidate in activeAdmins)
        {
            if (
                !current.Has(Permissions.AssignRoles)
                && candidate.id != current.Id
            )
                continue;
            var actor = await identity.GetActorAsync(candidate.id, ct);
            if (CanReview(actor))
                eligible.Add(candidate);
        }
        return eligible;
    }

    public async Task<object> ReportQueueAsync(
        Actor admin,
        int page,
        string? status,
        string? scope,
        CancellationToken ct
    )
    {
        var current = await RequireModeratorAsync(admin.Id, ct);
        page = Math.Clamp(page, 1, 1000);
        var query = Reports.AsNoTracking();
        if (!current.Has(Permissions.AssignRoles))
            query = query.Where(row =>
                row.ModeratorId == null || row.ModeratorId == current.Id
            );
        query = (status ?? "Open") switch
        {
            "Open" => query.Where(row => row.ResolvedAt == null),
            "Investigating" => query.Where(row =>
                row.ResolvedAt == null && row.InvestigationAt != null
            ),
            "Resolved" => query.Where(row => row.ResolvedAt != null),
            _ => throw AcademicStudy.Invalid("Chọn trạng thái báo cáo hợp lệ."),
        };
        query = (scope ?? "All") switch
        {
            "All" => query,
            "Mine" => query.Where(row => row.ModeratorId == current.Id),
            "Unassigned" => query.Where(row => row.ModeratorId == null),
            _ => throw AcademicStudy.Invalid("Chọn phạm vi báo cáo hợp lệ."),
        };
        var items = await (
            from report in query
            join comment in Comments.AsNoTracking()
                on report.CommentId equals comment.Id
            orderby report.CreatedAt descending, report.Id
            select new
            {
                report.Id,
                report.CommentId,
                report.Reason,
                report.CreatedAt,
                report.Revision,
                report.ModeratorId,
                report.InvestigationAt,
                report.InvestigationNote,
                report.ResolvedAt,
                report.Resolution,
                report.HiddenOnResolution,
                comment.CourseVersionId,
                comment.LessonId,
                comment.Text,
                comment.RemovedAt,
            }
        )
            .Skip((page - 1) * PageSize)
            .Take(PageSize + 1)
            .ToArrayAsync(ct);
        return new
        {
            page,
            hasMore = items.Length > PageSize,
            items = items.Take(PageSize),
            canAssign = current.Has(Permissions.AssignRoles),
        };
    }

    public async Task ChangeReportWorkflowAsync(
        Actor admin,
        Guid id,
        ReportWorkflow input,
        CancellationToken ct
    )
    {
        var reason = Required(input.Reason, 500);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var current = await RequireModeratorAsync(admin.Id, ct);
        var row = await Reports.SingleOrDefaultAsync(
            report => report.Id == id,
            ct
        ) ?? throw AcademicStudy.Missing();
        if (row.Revision != input.Revision || row.ResolvedAt.HasValue)
            throw Conflict();
        var formerModerator = row.ModeratorId;
        var wasInvestigating = row.InvestigationAt.HasValue;
        var now = clock.GetUtcNow();
        switch (input.Action)
        {
            case "assign" when input.ModeratorId is Guid candidate:
                if (
                    !current.Has(Permissions.AssignRoles)
                    && (candidate != current.Id || formerModerator.HasValue)
                )
                    throw ModerationDenied();
                await RequireModeratorAsync(candidate, ct);
                if (candidate == formerModerator)
                    throw Conflict();
                row.ModeratorId = candidate;
                row.InvestigationAt = null;
                row.InvestigationNote = null;
                break;
            case "investigate":
                if (row.ModeratorId != current.Id)
                    throw ModerationDenied();
                row.InvestigationAt = now;
                row.InvestigationNote = reason;
                break;
            default:
                throw AcademicStudy.Invalid(
                    "Chọn phân công hoặc ghi nhận điều tra."
                );
        }
        row.Revision = Guid.NewGuid();
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    current.Id,
                    "discussions.report." + input.Action,
                    "DiscussionReport",
                    id,
                    now,
                    row.Revision,
                    new
                    {
                        reason,
                        moderatorBefore = formerModerator,
                        moderatorAfter = row.ModeratorId,
                        investigatingBefore = wasInvestigating,
                        investigatingAfter = row.InvestigationAt.HasValue,
                    }
                )
            );
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task DecideReportAsync(
        Actor admin,
        Guid id,
        ReportDecision input,
        CancellationToken ct
    )
    {
        var reason = Required(input.Reason, 500);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var current = await RequireModeratorAsync(admin.Id, ct);
        var row = await Reports.SingleOrDefaultAsync(
            report => report.Id == id,
            ct
        ) ?? throw AcademicStudy.Missing();
        if (row.Revision != input.Revision || row.ResolvedAt.HasValue)
            throw Conflict();
        if (row.ModeratorId is Guid moderator)
        {
            if (moderator != current.Id)
                throw ModerationDenied();
            if (!row.InvestigationAt.HasValue)
                throw new UseCaseException(
                    409,
                    "academic.report_investigation_required",
                    "Ghi nhận điều tra trước khi xử lý báo cáo."
                );
        }
        var comment = await Comments.SingleAsync(
            comment => comment.Id == row.CommentId,
            ct
        );
        var at = clock.GetUtcNow();
        row.Resolution = reason;
        row.ResolvedAt = at;
        row.ModeratorId ??= current.Id;
        row.HiddenOnResolution = input.Hide;
        row.Revision = Guid.NewGuid();
        var wasVisible = !comment.RemovedAt.HasValue;
        if (input.Hide && wasVisible)
            Hide(comment, at);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    admin.Id,
                    input.Hide
                        ? "discussions.hide"
                        : "discussions.dismiss_report",
                    "DiscussionComment",
                    comment.Id,
                    at,
                    row.Id,
                    new
                    {
                        reason,
                        visibleBefore = wasVisible,
                        visibleAfter = !comment.RemovedAt.HasValue,
                    }
                )
            );
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task<Actor> RequireModeratorAsync(
        Guid id,
        CancellationToken ct
    )
    {
        var actor = await identity.GetActorAsync(id, ct);
        return CanReview(actor) ? actor! : throw ModerationDenied();
    }

    private static bool CanReview(Actor? actor) =>
        actor?.AccountKind == "Admin"
        && actor.Has(Permissions.AdminAccess)
        && actor.Has(Permissions.Review);

    private static UseCaseException ModerationDenied() =>
        new(
            403,
            "academic.moderation_forbidden",
            "Bạn không có quyền xử lý báo cáo này."
        );

    private IQueryable<AcademicDiscussionComment> ScopedComments(
        Guid versionId,
        Guid lessonId
    ) =>
        Comments.Where(comment =>
            comment.CourseVersionId == versionId && comment.LessonId == lessonId
        );

    private async Task<Guid> RequireAccessAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        CancellationToken ct
    )
    {
        var query = db
            .CourseVersions.AsNoTracking()
            .Where(version =>
                version.Id == versionId
                && version.Status == PublicationStatus.Published
                && version.Lessons.Any(lesson => lesson.Id == lessonId)
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == versionId)
            );
        query = actor.AccountKind switch
        {
            "Teacher" => query.Where(version => version.AuthorId == actor.Id),
            "Learner" => query.Where(version =>
                db.Enrollments.Any(enrollment =>
                    enrollment.CourseVersionId == version.Id
                    && enrollment.UserId == actor.Id
                    && enrollment.Status != EnrollmentStatus.Withdrawn
                )
            ),
            _ => throw AcademicStudy.Missing(),
        };
        return await query
            .Select(version => (Guid?)version.CourseId)
            .SingleOrDefaultAsync(ct)
            ?? throw AcademicStudy.Missing();
    }

    private static object Project(
        AcademicDiscussionComment comment,
        Guid actor,
        IReadOnlyDictionary<Guid, string?> names
    ) =>
        new
        {
            comment.Id,
            name = comment.RemovedAt.HasValue
                ? null
                : names.GetValueOrDefault(comment.AuthorId),
            comment.AuthorKind,
            text = comment.RemovedAt.HasValue ? "" : comment.Text,
            comment.CreatedAt,
            comment.EditedAt,
            comment.RemovedAt,
            comment.Revision,
            own = comment.AuthorId == actor,
        };

    private static bool CanModerate(Actor actor) =>
        actor.AccountKind == "Teacher" && actor.Has(Permissions.Create);

    private static void Hide(
        AcademicDiscussionComment comment,
        DateTimeOffset at
    )
    {
        comment.RemovedAt = at;
        comment.Revision = Guid.NewGuid();
    }

    private static void CheckReplay(
        AcademicDiscussionComment earlier,
        Actor actor,
        Guid versionId,
        Guid lessonId,
        NewComment input,
        string text
    )
    {
        if (
            earlier.AuthorId != actor.Id
            || earlier.CourseVersionId != versionId
            || earlier.LessonId != lessonId
            || earlier.ParentId != input.ParentId
            || earlier.Text != text
            || earlier.RemovedAt.HasValue
        )
            throw Conflict();
    }

    private static string Required(string? value, int max) =>
        value?.Trim() is { Length: > 0 } text && text.Length <= max
            ? text
            : throw AcademicStudy.Invalid(
                $"Nội dung phải có từ 1 đến {max:N0} ký tự."
            );

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict();
        }
    }

    private static bool Duplicate(DbUpdateException error) =>
        error.InnerException is SqlException { Number: 2601 or 2627 };

    private static UseCaseException Conflict() =>
        new(
            409,
            "academic.discussion_conflict",
            "Nội dung đã thay đổi. Hãy tải lại và thử lại."
        );
}
