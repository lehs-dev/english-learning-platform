using System.Runtime.CompilerServices;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DailyPlanStore(
    StudyDbContext db,
    StudyDayStore studyDays,
    TimeProvider clock
) : IDailyPlanStore
{
    private DbSet<DailyPlanRow> Plans => db.Set<DailyPlanRow>();
    private DbSet<DailyPlanReceipt> Receipts => db.Set<DailyPlanReceipt>();

    private IQueryable<Enrollment> Owned(Guid learnerId) =>
        db.Enrollments.AsNoTracking().Where(e => e.UserId == learnerId);

    private IQueryable<CourseVersion> AvailableVersions =>
        db
            .CourseVersions.AsNoTracking()
            .Where(v =>
                v.Status == PublicationStatus.Published
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == v.Id)
            );

    private IQueryable<Session> OwnedSessions(Guid learnerId) =>
        db
            .Sessions.AsNoTracking()
            .Where(s =>
                Owned(learnerId)
                    .Any(e =>
                        e.Id == s.EnrollmentId
                        && e.CourseVersionId == s.CourseVersionId
                    )
            );

    private IQueryable<Session> OpenSessions(Guid learnerId) =>
        OwnedSessions(learnerId)
            .Where(s =>
                s.EndedAt == null
                && (
                    s.Status == SessionStatus.Active
                    || s.Status == SessionStatus.Paused
                )
                && Owned(learnerId)
                    .Any(e =>
                        e.Id == s.EnrollmentId
                        && e.Status != EnrollmentStatus.Withdrawn
                    )
                && AvailableVersions.Any(v => v.Id == s.CourseVersionId)
            );

    private IQueryable<LearnerVocabulary> Bank(Guid learnerId) =>
        db.Set<LearnerVocabulary>()
            .AsNoTracking()
            .Where(v => v.UserId == learnerId);

    private IQueryable<CurriculumItem> SelectedItems(
        Guid learnerId,
        DateTimeOffset now
    ) =>
        db.Set<CurriculumItem>()
            .AsNoTracking()
            .Where(i =>
                db.Set<LearnerPathSelection>()
                    .Any(s =>
                        s.LearnerId == learnerId
                        && s.EndedAt == null
                        && s.CurriculumVersionId == i.CurriculumVersionId
                    )
                && db.Set<CurriculumVersion>()
                    .Any(v =>
                        v.Id == i.CurriculumVersionId && v.PublishedAt <= now
                    )
            );

    public async Task<DailyPlanView> GetAsync(
        Guid learnerId,
        DateOnly? date,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        await studyDays.AcquireAsync(learnerId, ct);
        var now = clock.GetUtcNow();
        var currentDate = (
            await studyDays.CurrentAsync(learnerId, now, ct)
        ).Date;
        var requested = date ?? currentDate;
        var plan = await Plans
            .AsNoTracking()
            .SingleOrDefaultAsync(
                p => p.LearnerId == learnerId && p.Date == requested,
                ct
            );
        var view = new DailyPlanView(
            learnerId,
            requested,
            plan is null ? null : await ViewAsync(plan, now, ct)
        );
        await tx.CommitAsync(ct);
        return view;
    }

    public async Task<DailyPlanView> ChangeAsync(
        Guid learnerId,
        DailyPlanInput input,
        bool regenerate,
        CancellationToken ct
    )
    {
        // Same transaction lock as study-day settings, completion and SRS commits.
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        await studyDays.AcquireAsync(learnerId, ct);
        var now = clock.GetUtcNow();
        var replay = await Receipts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.LearnerId == learnerId && x.RequestId == input.RequestId,
                ct
            );
        if (replay is not null)
        {
            if (
                replay.Date != input.ExpectedDate
                || replay.ExpectedRevision != input.ExpectedRevision
            )
                throw new UseCaseException(
                    409,
                    "plan.request_conflict",
                    "Request ID was already used."
                );
            var recorded = await Plans
                .AsNoTracking()
                .SingleAsync(
                    p => p.Id == replay.PlanId && p.LearnerId == learnerId,
                    ct
                );
            // Receipt replay is a read-through of the original plan identity, not a new command.
            // Return the current revision/projection, never overwrite later regeneration.
            var replayView = await ViewAsync(recorded, now, ct);
            await tx.CommitAsync(ct);
            return new(learnerId, recorded.Date, replayView);
        }
        var day = await studyDays.StageDayAsync(learnerId, now, ct);
        if (day.Date != input.ExpectedDate)
            throw new UseCaseException(
                409,
                "plan.day_changed",
                "Study day changed. Reload."
            );
        var plan = await Plans.SingleOrDefaultAsync(
            p => p.LearnerId == learnerId && p.Date == day.Date,
            ct
        );
        if (
            regenerate
            && (plan is null || plan.Revision != input.ExpectedRevision)
        )
            throw new UseCaseException(
                409,
                "plan.revision_changed",
                "Plan changed. Reload."
            );
        if (plan is null || regenerate)
        {
            var previous = plan is null
                ? Array.Empty<PlanTask>()
                : await ProjectAsync(plan, now, ct);
            if (plan is null)
            {
                plan = new DailyPlanRow(learnerId, day);
                Plans.Add(plan);
            }
            if (
                plan.PlannerVersion != DailyPlanner.Version
                || plan.DurationVersion != PlanDurationV1.Version
            )
                throw new UseCaseException(
                    409,
                    "plan.version_unavailable",
                    "Pinned planner version is unavailable."
                );
            var selection = new PlanSelectionBuilder(
                plan.GoalMinutes * 60,
                previous,
                now
            );
            await foreach (
                var candidate in CandidatesAsync(
                    learnerId,
                    now,
                    plan.EndUtc,
                    ct
                )
            )
            {
                var remainingBefore = selection.RemainingSeconds;
                selection.Consider(candidate);
                // duration/1 has no authored metadata in current schemas; 30s is
                // the minimum of every supported source. Stop only when no later task can fit.
                if (
                    remainingBefore < PlanDurationV1.DueReviewSeconds
                    && candidate.Seconds is > 0
                )
                    break;
            }
            plan.Replace(JsonSerializer.Serialize(selection.Finish()));
        }
        Receipts.Add(
            new DailyPlanReceipt(
                learnerId,
                input.RequestId,
                plan.Id,
                day.Date,
                input.ExpectedRevision
            )
        );
        await db.SaveChangesAsync(ct);
        var view = await ViewAsync(plan, now, ct);
        await tx.CommitAsync(ct);
        return new(learnerId, day.Date, view);
    }

    public async Task<DailyPlanLaunch> ResolveAsync(
        Guid learnerId,
        Guid planId,
        Guid taskId,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        await studyDays.AcquireAsync(learnerId, ct);
        var now = clock.GetUtcNow();
        var plan = await Plans
            .AsNoTracking()
            .SingleOrDefaultAsync(
                p => p.Id == planId && p.LearnerId == learnerId,
                ct
            );
        if (plan is null || now < plan.StartUtc || now >= plan.EndUtc)
            throw NotFound();
        var task = (
            await ProjectAsync(plan, now, ct, taskId)
        ).SingleOrDefault();
        if (task is null || task.Status is not ("Pending" or "InProgress"))
            throw NotFound();
        var target = task.Target;
        Guid? open = null;
        string? meaning = null;
        if (target.Kind == PlanTaskKind.DueReview)
        {
            meaning = await (
                from item in Bank(learnerId)
                join entry in db.Set<VocabularyEntry>().AsNoTracking()
                    on item.EntryId equals entry.Id
                where
                    item.Id == target.TargetId
                    && item.Revision == target.CycleRevision
                    && !item.IsSuspended
                    && entry.RetiredAt == null
                    && item.DueAt <= now
                select entry.Meaning
            ).SingleOrDefaultAsync(ct);
            if (meaning is null)
                throw NotFound();
        }
        else if (target.Kind == PlanTaskKind.NewVocabulary)
        {
            meaning = await AuthoredVocabulary
                .Active(db)
                .Where(e => e.Id == target.TargetId)
                .Select(e => e.Meaning)
                .SingleOrDefaultAsync(ct);
            if (meaning is null)
                throw NotFound();
        }
        else
        {
            var assignedAt =
                target.Kind == PlanTaskKind.Assignment
                    ? await TeacherAssignmentQueries
                        .Own(db, learnerId)
                        .Where(a => a.Id == target.TargetId)
                        .Select(a => (DateTimeOffset?)a.AssignedAt)
                        .SingleAsync(ct)
                    : null;
            open = await OpenSessions(learnerId)
                .Where(s =>
                    (assignedAt == null || s.StartedAt >= assignedAt)
                    && s.CourseVersionId == target.CourseVersionId
                    && s.LessonId == target.LessonId
                    && (
                        target.Kind != PlanTaskKind.Resume
                        || s.Id == target.TargetId
                    )
                )
                .Select(s => (Guid?)s.Id)
                .FirstOrDefaultAsync(ct);
            var enrollment = await Owned(learnerId)
                .Where(e =>
                    e.CourseVersionId == target.CourseVersionId
                    && e.Status != EnrollmentStatus.Withdrawn
                )
                .Select(e => (Guid?)e.Id)
                .SingleOrDefaultAsync(ct);
            target = target with { EnrollmentId = enrollment };
        }
        await tx.CommitAsync(ct);
        return new(learnerId, planId, taskId, target, open, meaning);
    }

    private static UseCaseException NotFound() =>
        new(404, "plan.task_not_found", "Task is not available.");

    private static PlanSelection Read(DailyPlanRow row) =>
        JsonSerializer.Deserialize<PlanSelection>(row.StateJson)
        ?? throw new InvalidOperationException("Invalid stored plan.");

    private async Task<DailyPlanDetail> ViewAsync(
        DailyPlanRow row,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var tasks = await ProjectAsync(row, now, ct);
        var seconds = tasks
            .Where(t => t.Status != "Unavailable")
            .Sum(t => t.Target.Seconds!.Value);
        var state =
            seconds == 0 ? "Empty"
            : seconds < row.GoalMinutes * 60 ? "Partial"
            : "Full";
        // Unavailable resources are retained as history without current content/launch details.
        var safe = tasks
            .Select(t =>
                t.Status == "Unavailable"
                    ? t with
                    {
                        Target = t.Target with
                        {
                            Title = "Học liệu không khả dụng",
                        },
                    }
                    : t
            )
            .ToArray();
        return new(
            row.Id,
            row.Revision,
            row.Date,
            row.TimeZoneId,
            row.GoalMinutes,
            row.StartUtc,
            row.EndUtc,
            row.PlannerVersion,
            row.DurationVersion,
            state,
            seconds,
            safe,
            Read(row).Skipped
        );
    }

    // Batch projections use only the pinned targets and owned facts within the plan window.
    // Chunk the target IDs to keep SQL parameters bounded even after many regenerations.
    private async Task<PlanTask[]> ProjectAsync(
        DailyPlanRow row,
        DateTimeOffset now,
        CancellationToken ct,
        Guid? taskId = null
    )
    {
        var output = new List<PlanTask>();
        foreach (
            var batch in Read(row)
                .Tasks.Where(t => taskId is null || t.Id == taskId)
                .Chunk(128)
        )
        {
            var pending = batch
                .Where(t => t.Status is not ("Completed" or "Unavailable"))
                .ToArray();
            if (pending.Length == 0)
            {
                output.AddRange(batch);
                continue;
            }
            var assignmentIds = pending
                .Where(t => t.Target.Kind == PlanTaskKind.Assignment)
                .Select(t => t.Target.TargetId)
                .ToArray();
            var assignments = TeacherAssignmentQueries
                .Own(db, row.LearnerId)
                .Where(a => assignmentIds.Contains(a.Id));
            var assignmentFacts =
                assignmentIds.Length == 0
                    ? Array.Empty<TeacherAssignmentFact>()
                    : await TeacherAssignmentQueries
                        .Facts(db, assignments)
                        .Where(f =>
                            f.CompletedAt >= row.StartUtc
                            && f.CompletedAt < row.EndUtc
                        )
                        .OrderBy(f => f.CompletedAt)
                        .ThenBy(f => f.SessionId)
                        .ToArrayAsync(ct);
            var eligibleRelations = TeacherAssignmentQueries.Active(db);
            var activeAssignments =
                assignmentIds.Length == 0
                    ? Array.Empty<TeacherAssignment>()
                    : await assignments
                        .Where(a =>
                            a.CancelledAt == null
                            && eligibleRelations.Any(r =>
                                r.Id == a.RelationshipId
                            )
                        )
                        .ToArrayAsync(ct);
            var reviewIds = pending
                .Where(t => t.Target.Kind == PlanTaskKind.DueReview)
                .Select(t => t.Target.TargetId)
                .Distinct()
                .ToArray();
            var entryIds = pending
                .Where(t => t.Target.Kind == PlanTaskKind.NewVocabulary)
                .Select(t => t.Target.TargetId)
                .Distinct()
                .ToArray();
            var lessonIds = pending
                .Where(t => t.Target.LessonId.HasValue)
                .Select(t => t.Target.LessonId!.Value)
                .Distinct()
                .ToArray();
            var versionIds = pending
                .Where(t => t.Target.CourseVersionId.HasValue)
                .Select(t => t.Target.CourseVersionId!.Value)
                .Distinct()
                .ToArray();
            var itemIds = pending
                .Where(t => t.Target.CurriculumItemId.HasValue)
                .Select(t => t.Target.CurriculumItemId!.Value)
                .Distinct()
                .ToArray();

            var reviews = await db.Set<ReviewLog>()
                .AsNoTracking()
                .Where(l =>
                    reviewIds.Contains(l.LearnerVocabularyId)
                    && l.ReviewedAt >= row.StartUtc
                    && l.ReviewedAt < row.EndUtc
                    && Bank(row.LearnerId)
                        .Any(v => v.Id == l.LearnerVocabularyId)
                )
                .Select(l => new
                {
                    l.Id,
                    l.LearnerVocabularyId,
                    l.PreviousRevision,
                    l.ReviewedAt,
                })
                .ToListAsync(ct);
            var due = await Bank(row.LearnerId)
                .Where(v =>
                    reviewIds.Contains(v.Id)
                    && !v.IsSuspended
                    && v.DueAt <= now
                    && db.Set<VocabularyEntry>()
                        .Any(e => e.Id == v.EntryId && e.RetiredAt == null)
                )
                .Select(v => new { v.Id, v.Revision })
                .ToListAsync(ct);
            var added = await Bank(row.LearnerId)
                .Where(v => entryIds.Contains(v.EntryId))
                .Select(v => new
                {
                    v.Id,
                    v.EntryId,
                    v.AddedAt,
                })
                .ToListAsync(ct);
            var complete = await OwnedSessions(row.LearnerId)
                .Where(s =>
                    lessonIds.Contains(s.LessonId)
                    && versionIds.Contains(s.CourseVersionId)
                    && s.Status == SessionStatus.Completed
                    && s.Completion != null
                    && s.CompletedAt >= row.StartUtc
                    && s.CompletedAt < row.EndUtc
                )
                .OrderBy(s => s.CompletedAt)
                .ThenBy(s => s.Id)
                .Select(s => new
                {
                    s.Id,
                    s.CourseVersionId,
                    s.LessonId,
                    s.CompletedAt,
                })
                .ToListAsync(ct);
            var open = await OpenSessions(row.LearnerId)
                .Where(s =>
                    lessonIds.Contains(s.LessonId)
                    && versionIds.Contains(s.CourseVersionId)
                )
                .Select(s => new
                {
                    s.Id,
                    s.CourseVersionId,
                    s.LessonId,
                    s.EnrollmentId,
                    s.StartedAt,
                })
                .ToListAsync(ct);
            var selected = await SelectedItems(row.LearnerId, now)
                .Where(i => itemIds.Contains(i.Id))
                .ToListAsync(ct);
            var available = await (
                from lesson in db.Set<Lesson>().AsNoTracking()
                join version in AvailableVersions
                    on EF.Property<Guid>(
                        lesson,
                        "CourseVersionId"
                    ) equals version.Id
                where
                    lessonIds.Contains(lesson.Id)
                    && versionIds.Contains(version.Id)
                select new
                {
                    LessonId = lesson.Id,
                    VersionId = version.Id,
                    Grammar = version.Topics.Any(t => t.Slug == "grammar"),
                    Current = db.Set<PublicationWindow>()
                        .Any(w =>
                            w.CourseVersionId == version.Id && w.EndedAt == null
                        ),
                }
            ).ToListAsync(ct);
            var enrollments = await Owned(row.LearnerId)
                .Where(e => versionIds.Contains(e.CourseVersionId))
                .ToListAsync(ct);
            var availableEntries = await (
                from item in SelectedItems(row.LearnerId, now)
                join vg in db.Set<VocabularyGroupRow>()
                    on item.VocabularyGroupId equals (Guid?)vg.Id
                join collection in db.Set<VocabularyCollectionRow>()
                    on vg.CollectionId equals collection.Id
                join membership in db.Set<VocabularyGroupEntryRow>()
                    on vg.Id equals membership.GroupId
                join entry in AuthoredVocabulary.Active(db)
                    on membership.EntryId equals entry.Id
                where
                    itemIds.Contains(item.Id)
                    && entryIds.Contains(entry.Id)
                    && item.VocabularyCollectionId == collection.Id
                    && collection.IsPublished
                    && entry.LanguageCode == "en"
                select new { ItemId = item.Id, EntryId = entry.Id }
            ).ToListAsync(ct);
            foreach (var task in batch)
            {
                if (task.Status is "Completed" or "Unavailable")
                {
                    output.Add(task);
                    continue;
                }
                var t = task.Target;
                Guid? fact = t.Kind switch
                {
                    PlanTaskKind.Assignment => assignmentFacts
                        .Where(f =>
                            f.AssignmentId == t.TargetId
                            && f.CompletedAt >= task.AddedAt
                        )
                        .Select(f => (Guid?)f.SessionId)
                        .FirstOrDefault(),
                    PlanTaskKind.DueReview => reviews
                        .Where(l =>
                            l.LearnerVocabularyId == t.TargetId
                            && l.PreviousRevision == t.CycleRevision
                            && l.ReviewedAt >= task.AddedAt
                        )
                        .Select(l => (Guid?)l.Id)
                        .SingleOrDefault(),
                    PlanTaskKind.NewVocabulary => added
                        .Where(v =>
                            v.EntryId == t.TargetId
                            && v.AddedAt >= task.AddedAt
                            && v.AddedAt < row.EndUtc
                        )
                        .Select(v => (Guid?)v.Id)
                        .SingleOrDefault(),
                    _ => complete
                        .Where(s =>
                            s.CourseVersionId == t.CourseVersionId
                            && s.LessonId == t.LessonId
                            && s.CompletedAt >= task.AddedAt
                            && (
                                t.Kind != PlanTaskKind.Resume
                                || s.Id == t.TargetId
                            )
                        )
                        .Select(s => (Guid?)s.Id)
                        .FirstOrDefault(),
                };
                if (fact.HasValue)
                {
                    output.Add(
                        task with
                        {
                            Status = "Completed",
                            CompletionFactId = fact,
                            Reason = null,
                        }
                    );
                    continue;
                }

                var curriculum = selected.SingleOrDefault(i =>
                    i.Id == t.CurriculumItemId
                    && i.CurriculumVersionId == t.CurriculumVersionId
                    && i.ChapterId == t.ChapterId
                );
                var lesson = available.SingleOrDefault(l =>
                    l.VersionId == t.CourseVersionId && l.LessonId == t.LessonId
                );
                var enrollment = enrollments.SingleOrDefault(e =>
                    e.CourseVersionId == t.CourseVersionId
                );
                var assignment = activeAssignments.SingleOrDefault(a =>
                    a.Id == t.TargetId
                    && a.EnrollmentId == t.EnrollmentId
                    && a.CourseVersionId == t.CourseVersionId
                    && a.LessonId == t.LessonId
                );
                var inProgress = open.Any(s =>
                    s.CourseVersionId == t.CourseVersionId
                    && s.LessonId == t.LessonId
                    && (
                        t.Kind != PlanTaskKind.Resume
                        || s.Id == t.TargetId
                            && s.EnrollmentId == t.EnrollmentId
                    )
                    && (
                        t.Kind != PlanTaskKind.Assignment
                        || assignment != null
                            && s.EnrollmentId == assignment.EnrollmentId
                            && s.StartedAt >= assignment.AssignedAt
                    )
                );
                var allowed = t.Kind switch
                {
                    PlanTaskKind.DueReview => due.Any(v =>
                        v.Id == t.TargetId && v.Revision == t.CycleRevision
                    ),
                    PlanTaskKind.NewVocabulary => curriculum is not null
                        && availableEntries.Any(e =>
                            e.ItemId == curriculum.Id && e.EntryId == t.TargetId
                        )
                        && !added.Any(v => v.EntryId == t.TargetId),
                    PlanTaskKind.Resume => inProgress,
                    PlanTaskKind.Assignment => assignment is not null,
                    PlanTaskKind.CurriculumLesson
                    or PlanTaskKind.EnrollmentLesson => lesson is not null
                        && (
                            !t.CurriculumItemId.HasValue
                            || curriculum is not null
                                && curriculum.CourseVersionId
                                    == t.CourseVersionId
                                && curriculum.LessonId == t.LessonId
                                && (
                                    curriculum.Kind
                                        != CurriculumResourceKind.GrammarLesson
                                    || lesson.Grammar
                                )
                        )
                        && (
                            enrollment is not null
                                ? enrollment.Status
                                    != EnrollmentStatus.Withdrawn
                                    && (
                                        !t.EnrollmentId.HasValue
                                        || t.EnrollmentId == enrollment.Id
                                    )
                                : t.Kind == PlanTaskKind.CurriculumLesson
                                    && lesson.Current
                        ),
                    _ => false,
                };
                output.Add(
                    allowed
                        ? task with
                        {
                            Status = inProgress ? "InProgress" : "Pending",
                            Reason = null,
                        }
                        : task with
                        {
                            Status = "Unavailable",
                            Reason = "resource_unavailable",
                        }
                );
            }
        }
        return output.ToArray();
    }

    private static string LessonScope(Guid version, Guid lesson) =>
        $"lesson:{version:D}:{lesson:D}";

    private async Task<int?> LessonSeconds(Guid lesson, CancellationToken ct)
    {
        // Current authored schemas have no duration metadata field. Only validated v1 activity types are supported.
        var schemas = await db
            .ContentBlocks.AsNoTracking()
            .Where(b => b.LessonId == lesson)
            .OrderBy(b => b.Position)
            .Select(b => b.SchemaVersion)
            .ToListAsync(ct);
        return PlanDurationV1.Lesson(
            schemas.Select(s => PlanDurationV1.Activity(s))
        );
    }

    private static async IAsyncEnumerable<T> Pages<T>(
        IOrderedQueryable<T> query,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        const int size = 128;
        for (var offset = 0; ; offset += size)
        {
            var page = await query.Skip(offset).Take(size).ToListAsync(ct);
            foreach (var item in page)
                yield return item;
            if (page.Count < size)
                yield break;
        }
    }

    private async IAsyncEnumerable<PlanCandidate> CandidatesAsync(
        Guid learnerId,
        DateTimeOffset now,
        DateTimeOffset endUtc,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        var open = OpenSessions(learnerId)
            .OrderByDescending(s => s.LastActivityAt)
            .ThenBy(s => s.Id);
        await foreach (var s in Pages(open, ct))
        {
            // Read only duration/committed state, never load answer rubrics or raw submissions.
            var remaining = await db.Set<SessionActivity>()
                .AsNoTracking()
                .Where(a =>
                    a.SessionId == s.Id
                    && (
                        a.Type == BlockType.Instruction
                            ? a.AcknowledgedAt == null
                                && (
                                    a.RequiresAcknowledgment
                                    || a.Position > s.Cursor
                                )
                            : !db.AnswerSubmissions.Any(x =>
                                x.SessionId == s.Id
                                && x.ExerciseId == a.ExerciseId
                            )
                    )
                )
                .Select(a => a.SchemaVersion)
                .ToListAsync(ct);
            var seconds = s.SnapshotVersion
                is 1
                    or Session.CourseLessonSnapshotVersion
                ? PlanDurationV1.Lesson(
                    remaining.Select(schema => PlanDurationV1.Activity(schema))
                )
                : null;
            yield return new(
                PlanTaskKind.Resume,
                LessonScope(s.CourseVersionId, s.LessonId),
                s.LessonTitle,
                seconds,
                s.Id,
                s.CourseVersionId,
                s.LessonId,
                s.EnrollmentId
            );
        }
        var ownAssignments = TeacherAssignmentQueries.Own(db, learnerId);
        var assignmentFacts = TeacherAssignmentQueries.Facts(
            db,
            ownAssignments
        );
        var eligibleRelations = TeacherAssignmentQueries.Active(db);
        var dueAssignments =
            from a in ownAssignments
            join lesson in db.Set<Lesson>().AsNoTracking()
                on a.LessonId equals lesson.Id
            where
                a.CancelledAt == null
                && a.DueAt != null
                && a.DueAt < endUtc
                && eligibleRelations.Any(r => r.Id == a.RelationshipId)
                && !assignmentFacts.Any(f => f.AssignmentId == a.Id)
            select new { Assignment = a, lesson.Title };
        await foreach (
            var item in Pages(
                dueAssignments
                    .OrderBy(x => x.Assignment.DueAt)
                    .ThenBy(x => x.Assignment.Id),
                ct
            )
        )
        {
            var a = item.Assignment;
            yield return new(
                PlanTaskKind.Assignment,
                LessonScope(a.CourseVersionId, a.LessonId),
                item.Title,
                await LessonSeconds(a.LessonId, ct),
                a.Id,
                a.CourseVersionId,
                a.LessonId,
                a.EnrollmentId
            );
        }
        var due =
            from item in Bank(learnerId)
            join entry in db.Set<VocabularyEntry>().AsNoTracking()
                on item.EntryId equals entry.Id
            where
                !item.IsSuspended
                && item.DueAt <= now
                && entry.RetiredAt == null
            select new
            {
                item.Id,
                item.Revision,
                entry.DisplayTerm,
                item.DueAt,
                EntryId = entry.Id,
            };
        await foreach (
            var item in Pages(
                due.OrderBy(x => x.DueAt)
                    .ThenBy(x => x.EntryId)
                    .ThenBy(x => x.Id),
                ct
            )
        )
            yield return new(
                PlanTaskKind.DueReview,
                $"review:{item.Id:D}:{item.Revision:D}",
                item.DisplayTerm,
                PlanDurationV1.DueReviewSeconds,
                item.Id,
                CycleRevision: item.Revision
            );

        var items =
            from item in SelectedItems(learnerId, now)
            join chapter in db.Set<CurriculumChapter>().AsNoTracking()
                on item.ChapterId equals chapter.Id
            orderby chapter.Position, item.Position, item.Id
            select new { Item = item, ChapterPosition = chapter.Position };
        var complete = OwnedSessions(learnerId)
            .Where(s =>
                s.Status == SessionStatus.Completed && s.Completion != null
            );
        await foreach (
            var resource in Pages(
                items
                    .OrderBy(x => x.ChapterPosition)
                    .ThenBy(x => x.Item.Position)
                    .ThenBy(x => x.Item.Id),
                ct
            )
        )
        {
            var item = resource.Item;
            if (item.Kind == CurriculumResourceKind.VocabularyGroup)
            {
                var entries =
                    from vg in db.Set<VocabularyGroupRow>().AsNoTracking()
                    join collection in db.Set<VocabularyCollectionRow>()
                        .AsNoTracking()
                        on vg.CollectionId equals collection.Id
                    join membership in db.Set<VocabularyGroupEntryRow>()
                        .AsNoTracking()
                        on vg.Id equals membership.GroupId
                    join entry in AuthoredVocabulary.Active(db)
                        on membership.EntryId equals entry.Id
                    where
                        vg.Id == item.VocabularyGroupId
                        && collection.Id == item.VocabularyCollectionId
                        && collection.IsPublished
                        && entry.LanguageCode == "en"
                        && !Bank(learnerId).Any(v => v.EntryId == entry.Id)
                    select new
                    {
                        entry.Id,
                        entry.DisplayTerm,
                        membership.Position,
                    };
                await foreach (
                    var entry in Pages(
                        entries.OrderBy(x => x.Position).ThenBy(x => x.Id),
                        ct
                    )
                )
                    yield return new(
                        PlanTaskKind.NewVocabulary,
                        $"new:{entry.Id:D}",
                        entry.DisplayTerm,
                        PlanDurationV1.NewVocabularySeconds,
                        entry.Id,
                        CurriculumVersionId: item.CurriculumVersionId,
                        ChapterId: item.ChapterId,
                        CurriculumItemId: item.Id
                    );
                continue;
            }
            if (
                item.CourseVersionId is not Guid versionId
                || item.LessonId is not Guid lessonId
                || await complete.AnyAsync(
                    s =>
                        s.CourseVersionId == versionId
                        && s.LessonId == lessonId,
                    ct
                )
            )
                continue;
            var enrollment = await Owned(learnerId)
                .SingleOrDefaultAsync(e => e.CourseVersionId == versionId, ct);
            if (enrollment?.Status == EnrollmentStatus.Withdrawn)
                continue;
            var title = await AvailableVersions
                .Where(v =>
                    v.Id == versionId
                    && (
                        item.Kind != CurriculumResourceKind.GrammarLesson
                        || v.Topics.Any(t => t.Slug == "grammar")
                    )
                    && (
                        enrollment != null
                        || db.Set<PublicationWindow>()
                            .Any(w =>
                                w.CourseVersionId == v.Id && w.EndedAt == null
                            )
                    )
                )
                .SelectMany(v => v.Lessons)
                .Where(l => l.Id == lessonId)
                .Select(l => l.Title)
                .SingleOrDefaultAsync(ct);
            if (title is null)
                continue;
            yield return new(
                PlanTaskKind.CurriculumLesson,
                LessonScope(versionId, lessonId),
                title,
                await LessonSeconds(lessonId, ct),
                lessonId,
                versionId,
                lessonId,
                enrollment?.Id,
                CurriculumVersionId: item.CurriculumVersionId,
                ChapterId: item.ChapterId,
                CurriculumItemId: item.Id
            );
        }
        var enrollments = Owned(learnerId)
            .Where(e =>
                e.Status != EnrollmentStatus.Withdrawn
                && AvailableVersions.Any(v => v.Id == e.CourseVersionId)
            )
            .Select(e => new
            {
                Enrollment = e,
                LastActivity = OwnedSessions(learnerId)
                    .Where(s => s.EnrollmentId == e.Id)
                    .Max(s => (DateTimeOffset?)s.LastActivityAt),
            })
            .OrderByDescending(e => e.LastActivity)
            .ThenByDescending(e => e.Enrollment.EnrolledAt)
            .ThenBy(e => e.Enrollment.Id);
        await foreach (var row in Pages(enrollments, ct))
        {
            var enrollment = row.Enrollment;
            var lessons =
                from l in db.Set<Lesson>().AsNoTracking()
                join section in db.Sections.AsNoTracking()
                    on l.SectionId equals section.Id
                where
                    EF.Property<Guid>(l, "CourseVersionId")
                        == enrollment.CourseVersionId
                    && !complete.Any(s =>
                        s.CourseVersionId == enrollment.CourseVersionId
                        && s.LessonId == l.Id
                    )
                select new
                {
                    l.Id,
                    l.Title,
                    SectionPosition = section.Position,
                    l.Position,
                };
            await foreach (
                var lesson in Pages(
                    lessons
                        .OrderBy(l => l.SectionPosition)
                        .ThenBy(l => l.Position)
                        .ThenBy(l => l.Id),
                    ct
                )
            )
                yield return new(
                    PlanTaskKind.EnrollmentLesson,
                    LessonScope(enrollment.CourseVersionId, lesson.Id),
                    lesson.Title,
                    await LessonSeconds(lesson.Id, ct),
                    lesson.Id,
                    enrollment.CourseVersionId,
                    lesson.Id,
                    enrollment.Id
                );
        }
    }
}
