using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Governance;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Governance;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseFeedbackStore(
    StudyDbContext db,
    MfaSessionContext session,
    IIdentityAccess identity,
    LearnerOnboarding learners,
    CoursePublicationStore publications,
    StudyDayStore studyDays,
    CourseReviewEligibilityStore eligibility,
    CourseReviewUseCases reviews,
    GovernanceAuthority authority,
    GovernanceMutationStore governance,
    TimeProvider clock
) : ICourseFeedback
{
    private const int PageSize = 20;
    private DbSet<ReportCase> Reports => db.Set<ReportCase>();
    private DbSet<CourseReviewReceipt> ReviewReceipts =>
        db.Set<CourseReviewReceipt>();
    private DbSet<ReportMutationReceipt> MutationReceipts =>
        db.Set<ReportMutationReceipt>();

    public async Task<RatingAggregate> RatingAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        // Public projection: visibility and aggregate are from one SQL query;
        // no identities, raw body or review identifiers leave this method.
        var result = await eligibility
            .Visible.Where(v => v.Id == versionId)
            .Select(v => new
            {
                Count = db.Set<CourseReview>()
                    .Count(r => r.CourseId == v.CourseId),
                Average = db.Set<CourseReview>()
                    .Where(r => r.CourseId == v.CourseId)
                    .Average(r => (decimal?)r.Rating),
            })
            .SingleOrDefaultAsync(ct)
            ?? throw Missing();
        return new(
            result.Count,
            result.Average.HasValue
                ? decimal.Round(result.Average.Value, 2)
                : null
        );
    }

    public async Task<CourseFeedbackView> OwnAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await ActorAsync(false, ct);
        var courseId = await LockVisibleAsync(versionId, ct);
        var own = await db.Set<CourseReview>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                r => r.UserId == actor.Id && r.CourseId == courseId,
                ct
            );
        var canReview = await eligibility.HasActiveOrCompletedEnrollmentAsync(
            actor.Id,
            courseId,
            ct
        );
        var rating = await RatingAsync(versionId, ct);
        await tx.CommitAsync(ct);
        return new(
            courseId,
            canReview,
            own is null ? null : ReviewDto(own),
            rating
        );
    }

    public async Task<OwnCourseReviewDto> ReviewAsync(
        Guid versionId,
        ReviewInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await ActorAsync(false, ct);
        Expect(actor.Id, input.ExpectedAccountId, input.RequestKey);
        await studyDays.AcquireAsync(actor.Id, ct);
        var courseId = await LockVisibleAsync(versionId, ct);
        if (
            !await eligibility.HasActiveOrCompletedEnrollmentAsync(
                actor.Id,
                courseId,
                ct
            )
        )
            throw new UseCaseException(
                403,
                "reviews.enrollment_required",
                "An eligible enrollment is required."
            );
        var body = Domain(() =>
            CourseReview.Validate(input.Rating, input.Body)
        );
        var hash = Hash(
            new
            {
                courseId,
                input.ExpectedRevision,
                input.Rating,
                body,
            }
        );
        var replay = await ReviewReceipts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                r => r.UserId == actor.Id && r.RequestKey == input.RequestKey,
                ct
            );
        if (replay is not null)
        {
            if (replay.CourseId != courseId || replay.PayloadHash != hash)
                throw Conflict();
            var current = await db.Set<CourseReview>()
                .AsNoTracking()
                .SingleAsync(
                    r =>
                        r.Id == replay.ReviewId
                        && r.UserId == actor.Id
                        && r.CourseId == courseId,
                    ct
                );
            await tx.CommitAsync(ct);
            return ReviewDto(current);
        }
        var now = clock.GetUtcNow();
        if (
            await ReviewReceipts.CountAsync(
                r => r.UserId == actor.Id && r.CreatedAt > now.AddMinutes(-10),
                ct
            ) >= 10
        )
            throw Limited();
        var currentRevision = await db.Set<CourseReview>()
            .Where(r => r.UserId == actor.Id && r.CourseId == courseId)
            .Select(r => (Guid?)r.Revision)
            .SingleOrDefaultAsync(ct);
        if (currentRevision != input.ExpectedRevision)
            throw new UseCaseException(
                409,
                "reviews.concurrent_update",
                "Reload the review before saving."
            );
        var result = await reviews.UpsertAsync(
            actor,
            input.ExpectedAccountId,
            versionId,
            input.Rating,
            body,
            input.ExpectedRevision,
            ct
        );
        ReviewReceipts.Add(
            new(actor.Id, input.RequestKey, courseId, result.Id, hash, now)
        );
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor.Id,
                    "reviews.save",
                    "CourseReview",
                    result.Id,
                    now,
                    result.Revision,
                    new { courseId, input.RequestKey }
                )
            );
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<ReportReceipt> ReportAsync(
        Guid targetId,
        bool dispute,
        ReportInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await ActorAsync(dispute, ct);
        Expect(actor.Id, input.ExpectedAccountId, input.RequestKey);
        Guid courseId,
            versionId;
        Guid? relationshipId = null;
        if (dispute)
        {
            var relation =
                actor.AccountKind == "Teacher"
                    ? await TeacherAssignmentQueries
                        .Consent(db)
                        .SingleOrDefaultAsync(
                            r => r.Id == targetId && r.TeacherId == actor.Id,
                            ct
                        )
                    : await db.Set<LearningRelationship>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            r => r.Id == targetId && r.LearnerId == actor.Id,
                            ct
                        );
            if (relation is null)
                throw Missing();
            await studyDays.AcquireAsync(relation.LearnerId, ct);
            versionId = relation.CourseVersionId;
            relationshipId = relation.Id;
            courseId = await db
                .CourseVersions.Where(v => v.Id == versionId)
                .Select(v => v.CourseId)
                .SingleAsync(ct);
            await publications.AcquireAsync(
                courseId,
                PublicationLock.Shared,
                ct
            );
        }
        else
        {
            versionId = targetId;
            await studyDays.AcquireAsync(actor.Id, ct);
            courseId = await LockVisibleAsync(versionId, ct);
        }
        var payload = ReportIntakePayload.CreateForCourse(
            courseId,
            input.RequestKey,
            input.Reason
        );
        var hash = dispute
            ? Hash(
                new
                {
                    courseId,
                    relationshipId,
                    payload.Reason,
                }
            )
            : payload.PayloadHash;
        var replay = await Reports
            .AsNoTracking()
            .SingleOrDefaultAsync(
                r =>
                    r.ReporterId == actor.Id
                    && r.RequestKey == input.RequestKey,
                ct
            );
        if (replay is not null)
        {
            if (
                replay.PayloadHash != hash
                || replay.CourseId != courseId
                || replay.RelationshipId != relationshipId
            )
                throw Conflict();
            await tx.CommitAsync(ct);
            return Receipt(replay);
        }
        var now = clock.GetUtcNow();
        if (
            await Reports.CountAsync(
                r =>
                    r.ReporterId == actor.Id
                    && r.CreatedAt > now.AddMinutes(-10),
                ct
            ) >= 5
        )
            throw Limited();
        var report = new ReportCase(
            Guid.NewGuid(),
            actor.Id,
            courseId,
            versionId,
            relationshipId,
            input.RequestKey,
            hash,
            payload.Reason,
            now
        );
        Reports.Add(report);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor.Id,
                    "reports.intake",
                    "Report",
                    report.Id,
                    now,
                    report.Revision,
                    new
                    {
                        courseId,
                        kind = report.Kind.ToString(),
                        relationshipId,
                    }
                )
            );
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Receipt(report);
    }

    public async Task<OwnReports> OwnReportsAsync(
        int page,
        CancellationToken ct
    )
    {
        Page(page);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await ActorAsync(true, ct);
        var query = Reports.AsNoTracking().Where(r => r.ReporterId == actor.Id);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(rows.Select(Receipt).ToArray(), total, page, PageSize);
    }

    public async Task<ModerationPage> QueueAsync(
        int page,
        string? stage,
        CancellationToken ct
    )
    {
        Page(page);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.ReadReports,
            false,
            false,
            ct
        );
        var query = Scoped(actor.UserId).AsNoTracking();
        if (stage is not null)
        {
            if (
                !Enum.GetNames<ModerationStage>()
                    .Contains(stage, StringComparer.Ordinal)
            )
                throw new UseCaseException(
                    400,
                    "reports.invalid_stage",
                    "Invalid report state."
                );
            var parsed = Enum.Parse<ModerationStage>(stage);
            query = query.Where(r => r.Stage == parsed);
        }
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(
            rows.Select(r => Item(r, actor.UserId)).ToArray(),
            total,
            page,
            PageSize
        );
    }

    public async Task<ModerationDetail> DetailAsync(
        Guid id,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.ReadReports,
            false,
            false,
            ct
        );
        var report = await Scoped(actor.UserId)
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw Missing();
        var assigned = report.AssigneeId == actor.UserId;
        var terminal =
            report.Stage
            is ModerationStage.Resolved
                or ModerationStage.Dismissed;
        var canAssign =
            !terminal && actor.Grants.Contains(Permissions.AssignReports);
        var canInvestigate =
            !terminal
            && assigned
            && actor.Grants.Contains(Permissions.InvestigateReports);
        var canResolve =
            !terminal
            && assigned
            && actor.Grants.Contains(Permissions.ResolveReports);
        var canDismiss =
            !terminal
            && assigned
            && actor.Grants.Contains(Permissions.DismissReports);
        var detail =
            assigned
            && (
                actor.Grants.Contains(Permissions.InvestigateReports)
                || actor.Grants.Contains(Permissions.ResolveReports)
                || actor.Grants.Contains(Permissions.DismissReports)
            );
        var candidates = new List<ModeratorCandidate>();
        if (canAssign)
        {
            var ids = await db.Set<ReportModeratorScope>()
                .Where(s => s.CourseId == report.CourseId)
                .OrderBy(s => s.ModeratorId)
                .Select(s => s.ModeratorId)
                .ToArrayAsync(ct);
            foreach (var candidate in ids)
                if (await EligibleAsync(candidate, report, ct))
                    candidates.Add(
                        new(
                            candidate,
                            candidate == actor.UserId
                                ? "Tôi"
                                : "Moderator " + candidate.ToString("D")[..8]
                        )
                    );
        }
        var remediations = canResolve
            ? await RemediationsAsync(report, actor, ct)
            : Array.Empty<DisputeRemediation>();
        await tx.CommitAsync(ct);
        return new(
            Item(report, actor.UserId),
            detail ? report.Reason : null,
            detail ? report.DecisionReason : null,
            detail ? report.Outcome : null,
            candidates,
            canAssign,
            canInvestigate,
            canResolve,
            canDismiss,
            remediations
        );
    }

    public async Task<ModerationItem> DecideAsync(
        Guid id,
        ModerationInput input,
        CancellationToken ct
    )
    {
        if (
            input.Action is null
            || !Enum.GetNames<ModerationAction>()
                .Contains(input.Action, StringComparer.Ordinal)
        )
            throw new UseCaseException(
                400,
                "reports.invalid_action",
                "Invalid moderation action."
            );
        var action = Enum.Parse<ModerationAction>(input.Action);
        var permission = action switch
        {
            ModerationAction.Assign => Permissions.AssignReports,
            ModerationAction.Investigate => Permissions.InvestigateReports,
            ModerationAction.Resolve => Permissions.ResolveReports,
            _ => Permissions.DismissReports,
        };
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(permission, false, true, ct);
        if (!actor.Grants.Contains(Permissions.ReadReports))
            throw GovernanceAuthority.Denied();
        Expect(actor.UserId, input.ExpectedAccountId, input.RequestKey);
        if (!await Scoped(actor.UserId).AnyAsync(r => r.Id == id, ct))
            throw Missing();
        var report = await Reports
            .AsTracking()
            .SingleAsync(r => r.Id == id, ct);
        if (
            actor.UserId == report.ReporterId
            || action != ModerationAction.Assign
                && report.AssigneeId != actor.UserId
        )
            throw Missing();
        var decision = Domain(() =>
            ModerationDecision.Create(
                action,
                input.ExpectedRevision,
                input.Reason,
                input.Outcome,
                input.AssigneeId
            )
        );
        if (
            input.Remediation is not null
                && (
                    action != ModerationAction.Resolve
                    || input.Remediation
                        is not (
                            "EndRelationship"
                            or "CloseOffering"
                            or "HideProfile"
                            or "SuspendTeacher"
                        )
                    || !input.ExpectedTargetRevision.HasValue
                    || input.ExpectedTargetRevision == Guid.Empty
                )
            || input.Remediation is null
                && input.ExpectedTargetRevision.HasValue
        )
            throw new UseCaseException(
                400,
                "reports.invalid_remediation",
                "Explicit resolution action and target revision required."
            );
        var hash = Hash(
            new
            {
                id,
                input.ExpectedRevision,
                action,
                decision.Reason,
                decision.Outcome,
                decision.AssigneeId,
                input.Remediation,
                input.ExpectedTargetRevision,
            }
        );
        var replay = await MutationReceipts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                r =>
                    r.ActorId == actor.UserId
                    && r.RequestKey == input.RequestKey,
                ct
            );
        if (replay is not null)
        {
            if (replay.ReportId != id || replay.PayloadHash != hash)
                throw Conflict();
            await tx.CommitAsync(ct);
            return Item(report, actor.UserId);
        }
        if (
            action == ModerationAction.Assign
            && (
                decision.AssigneeId == report.ReporterId
                || !await EligibleAsync(decision.AssigneeId!.Value, report, ct)
            )
        )
            throw new UseCaseException(
                400,
                "reports.ineligible_assignee",
                "Assignee is not eligible for this course."
            );
        var now = clock.GetUtcNow();
        var previousStage = report.Stage;
        var previousRevision = report.Revision;
        Domain(() =>
        {
            report.Apply(decision, actor.UserId, Guid.NewGuid(), now);
            return true;
        });
        if (input.Remediation is not null)
            await RemediateAsync(
                report,
                actor,
                input.Remediation,
                input.ExpectedTargetRevision!.Value,
                now,
                ct
            );
        MutationReceipts.Add(
            new(actor.UserId, input.RequestKey, id, hash, report.Revision, now)
        );
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor.UserId,
                    "reports." + action.ToString().ToLowerInvariant(),
                    "Report",
                    id,
                    now,
                    report.Revision,
                    new
                    {
                        report.CourseId,
                        kind = report.Kind.ToString(),
                        previousStage = previousStage.ToString(),
                        stage = report.Stage.ToString(),
                        previousRevision,
                        revision = report.Revision,
                        report.AssigneeId,
                        requestKey = input.RequestKey,
                        remediation = input.Remediation,
                    }
                )
            );
        await db.SaveChangesAsync(ct);
        if (input.Remediation == "SuspendTeacher")
            await authority.RequireLastEligibleAsync(ct);
        await tx.CommitAsync(ct);
        return Item(report, actor.UserId);
    }

    private async Task<DisputeRemediation[]> RemediationsAsync(
        ReportCase report,
        CurrentGovernanceActor actor,
        CancellationToken ct
    )
    {
        if (
            report.RelationshipId is not Guid rid
            || report.Kind != ReportTargetKind.GuidedRelationship
        )
            return [];
        var relation = await db.Set<LearningRelationship>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                r => r.Id == rid && r.CourseVersionId == report.TargetVersionId,
                ct
            );
        if (relation is null)
            return [];
        var options = new List<DisputeRemediation>();
        if (relation.EndedAt == null)
            options.Add(new("EndRelationship", relation.Revision));
        var offering = await db.Set<TeacherOffering>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                o =>
                    o.Id == relation.OfferingId
                    && o.TeacherId == relation.TeacherId
                    && o.CourseId == report.CourseId,
                ct
            );
        if (offering?.IsOpen == true)
            options.Add(new("CloseOffering", offering.Revision));
        // Global profile/account changes additionally require the independent
        // Teacher-wide authority, not merely one course case.
        if (
            actor.Scopes.Contains(UserManagementScope.AllTeachers)
            && actor.Grants.Contains(Permissions.TeacherProfileReview)
        )
        {
            var profile = await db.Set<TeacherPublicProfile>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.TeacherId == relation.TeacherId,
                    ct
                );
            if (
                profile is not null
                && (
                    profile.VisibleEpoch.HasValue
                    || profile.Status == TeacherProfileStatus.Pending
                )
            )
                options.Add(new("HideProfile", profile.Revision));
        }
        if (
            actor.Scopes.Contains(UserManagementScope.AllTeachers)
            && actor.Grants.Contains(Permissions.SuspendUsers)
        )
        {
            var state = await db
                .AccountStates.AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.UserId == relation.TeacherId
                        && x.AccountKind == "Teacher"
                        && x.ActivationState == "Active"
                        && !x.IsSuspended,
                    ct
                );
            if (
                state is not null
                && !(
                    await CurrentIdentityGrants.ReadGovernanceAsync(
                        db,
                        state.UserId,
                        ct
                    )
                ).Contains(Permissions.AdminAccess)
            )
                options.Add(new("SuspendTeacher", state.Rev));
        }
        return options.ToArray();
    }

    private async Task RemediateAsync(
        ReportCase report,
        CurrentGovernanceActor actor,
        string action,
        Guid expected,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var options = await RemediationsAsync(report, actor, ct);
        if (!options.Any(x => x.Action == action))
            throw Missing();
        if (
            !options.Any(x =>
                x.Action == action && x.TargetRevision == expected
            )
        )
            throw new UseCaseException(
                409,
                "reports.target_changed",
                "Remediation target changed. Refresh the case."
            );
        var relation = await db.Set<LearningRelationship>()
            .AsTracking()
            .SingleAsync(
                r =>
                    r.Id == report.RelationshipId
                    && r.CourseVersionId == report.TargetVersionId,
                ct
            );
        await studyDays.AcquireAsync(relation.LearnerId, ct);
        await publications.AcquireAsync(
            report.CourseId,
            PublicationLock.Shared,
            ct
        );
        var next = Guid.NewGuid();
        Guid target;
        string type;
        switch (action)
        {
            case "EndRelationship":
                Domain(() =>
                {
                    relation.EndForDispute(expected, next, now);
                    return true;
                });
                target = relation.Id;
                type = "LearningRelationship";
                break;
            case "CloseOffering":
                var offering = await db.Set<TeacherOffering>()
                    .AsTracking()
                    .SingleAsync(
                        x =>
                            x.Id == relation.OfferingId
                            && x.CourseId == report.CourseId
                            && x.TeacherId == relation.TeacherId,
                        ct
                    );
                Domain(() =>
                {
                    offering.Change(expected, next, offering.Capacity, false);
                    return true;
                });
                target = offering.Id;
                type = "TeacherOffering";
                break;
            case "HideProfile":
                var profile = await db.Set<TeacherPublicProfile>()
                    .AsTracking()
                    .SingleAsync(x => x.TeacherId == relation.TeacherId, ct);
                Domain(() =>
                {
                    profile.Hide(expected, next);
                    return true;
                });
                target = profile.Id;
                type = "TeacherPublicProfile";
                break;
            case "SuspendTeacher":
                // Do not copy private dispute details into a broadly visible
                // account field. The exact reason is on the assigned case.
                var suspension = await governance.StageSuspensionAsync(
                    actor,
                    relation.TeacherId,
                    expected,
                    true,
                    "Guided dispute moderation decision",
                    ct
                );
                next = suspension.Revision;
                target = relation.TeacherId;
                type = "Account";
                break;
            default:
                throw Missing();
        }
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor.UserId,
                    "reports.remediation." + action,
                    type,
                    target,
                    now,
                    next,
                    new
                    {
                        reportId = report.Id,
                        report.CourseId,
                        expectedRevision = expected,
                        revision = next,
                    }
                )
            );
    }

    private IQueryable<ReportCase> Scoped(Guid moderatorId) =>
        Reports.Where(r =>
            db.Set<ReportModeratorScope>()
                .Any(s =>
                    s.ModeratorId == moderatorId && s.CourseId == r.CourseId
                )
            && r.ReporterId != moderatorId
            && !db.Set<EStudy.Domain.Identity.TeacherAccountLink>()
                .Any(l =>
                    l.LearnerId == moderatorId && l.TeacherId == r.ReporterId
                )
            && !db.CourseVersions.Any(v =>
                v.CourseId == r.CourseId
                && (
                    v.AuthorId == moderatorId
                    || db.Set<EStudy.Domain.Identity.TeacherAccountLink>()
                        .Any(l =>
                            l.LearnerId == moderatorId
                            && l.TeacherId == v.AuthorId
                        )
                )
            )
            && !db.CourseVersions.Any(v =>
                v.CourseId == r.CourseId
                && v.Contributors.Any(c =>
                    c.UserId == moderatorId
                    || db.Set<TeacherAccountLink>()
                        .Any(l =>
                            l.LearnerId == moderatorId
                            && l.TeacherId == c.UserId
                        )
                )
            )
            && !db.Set<LearningRelationship>()
                .Any(x =>
                    x.Id == r.RelationshipId
                    && (
                        x.LearnerId == moderatorId
                        || x.TeacherId == moderatorId
                        || db.Set<EStudy.Domain.Identity.TeacherAccountLink>()
                            .Any(l =>
                                l.LearnerId == moderatorId
                                && l.TeacherId == x.TeacherId
                            )
                    )
                )
        );

    private async Task<bool> EligibleAsync(
        Guid candidate,
        ReportCase report,
        CancellationToken ct
    )
    {
        if (!await Scoped(candidate).AnyAsync(r => r.Id == report.Id, ct))
            return false;
        var actor = await identity.GetActorAsync(candidate, ct);
        return actor is not null
            && actor.Has(Permissions.AdminAccess)
            && actor.Has(Permissions.ReadReports)
            && actor.Has(Permissions.InvestigateReports)
            && (
                actor.Has(Permissions.ResolveReports)
                || actor.Has(Permissions.DismissReports)
            )
            && await db.AccountStates.AnyAsync(
                s =>
                    s.UserId == candidate
                    && s.AccountKind != "Teacher"
                    && s.ActivationState == "Active"
                    && !s.IsSuspended,
                ct
            )
            && await db.Users.AnyAsync(
                u =>
                    u.Id == candidate
                    && u.EmailConfirmed
                    && u.PasswordHash != null
                    && (
                        !u.LockoutEnabled
                        || u.LockoutEnd == null
                        || u.LockoutEnd <= clock.GetUtcNow()
                    ),
                ct
            );
    }

    private async Task<Actor> ActorAsync(
        bool teacherAllowed,
        CancellationToken ct
    )
    {
        var ticket = await session.ReadAsync()
            ?? throw GovernanceAuthority.Denied();
        var actor = await identity.GetActorAsync(ticket.UserId, ct)
            ?? throw GovernanceAuthority.Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || actor.Has(Permissions.AdminAccess)
            || !await db.Users.AnyAsync(
                u => u.Id == actor.Id && u.SecurityStamp == ticket.Stamp,
                ct
            )
        )
            throw GovernanceAuthority.Denied();
        if (actor.AccountKind == "Learner")
            await learners.RequireEligibleAsync(actor, ct);
        else if (
            !teacherAllowed
            || actor.AccountKind != "Teacher"
            || !await TeacherAccessQuery
                .EligibleTeachers(db, Permissions.ManageOwnTeacherRelationships)
                .ContainsAsync(actor.Id, ct)
        )
            throw GovernanceAuthority.Denied();
        return actor;
    }

    private async Task<Guid> LockVisibleAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        var courseId = await eligibility.ResolveVisibleCourseAsync(
            versionId,
            ct
        ) ?? throw Missing();
        await publications.AcquireAsync(courseId, PublicationLock.Shared, ct);
        if (
            await eligibility.ResolveVisibleCourseAsync(versionId, ct)
            != courseId
        )
            throw Missing();
        return courseId;
    }

    private static OwnCourseReviewDto ReviewDto(CourseReview r) =>
        new(r.Id, r.CourseId, r.Rating, r.Body, r.Revision, r.UpdatedAt);

    private static ReportReceipt Receipt(ReportCase r) =>
        new(
            r.Id,
            r.Kind.ToString(),
            r.CourseId,
            r.Stage.ToString(),
            r.Revision,
            r.CreatedAt,
            r.ResolvedAt
        );

    private static ModerationItem Item(ReportCase r, Guid actor) =>
        new(
            r.Id,
            r.Kind.ToString(),
            r.CourseId,
            r.Stage.ToString(),
            r.AssigneeId == actor,
            r.Revision,
            r.CreatedAt,
            r.ResolvedAt
        );

    private static void Page(int page)
    {
        if (page < 1 || page > 1000)
            throw new UseCaseException(
                400,
                "reports.invalid_page",
                "Invalid page."
            );
    }

    private static void Expect(Guid actor, Guid expected, Guid key)
    {
        if (actor != expected)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh current account."
            );
        if (key == Guid.Empty)
            throw new UseCaseException(
                400,
                "reports.invalid_request",
                "Request key required."
            );
    }

    private static string Hash<T>(T value)
    {
        try
        {
            return Convert.ToHexString(
                SHA256.HashData(
                    new UTF8Encoding(false, true).GetBytes(
                        JsonSerializer.Serialize(value)
                    )
                )
            );
        }
        catch (EncoderFallbackException)
        {
            throw new UseCaseException(
                400,
                "reports.invalid_request",
                "Invalid text."
            );
        }
    }

    private static T Domain<T>(Func<T> action)
    {
        try
        {
            return action();
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(
                ex.Code
                    is "reports.concurrent_update"
                        or "reports.terminal_state"
                        or "reports.invalid_transition"
                        or "guided.relationship_conflict"
                        or "guided.stale_offering"
                        or "teacher_profile.conflict"
                    ? 409
                    : 400,
                ex.Code,
                ex.Message
            );
        }
    }

    private static UseCaseException Missing() =>
        new(404, "reports.not_found", "Resource unavailable.");

    private static UseCaseException Conflict() =>
        new(409, "reports.request_conflict", "Request key was already used.");

    private static UseCaseException Limited() =>
        new(429, "reports.rate_limit", "Too many operations. Try again later.");
}
