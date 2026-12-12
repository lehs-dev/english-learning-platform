using System.Runtime.CompilerServices;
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

internal sealed class DailyPlanQueries(StudyDbContext db) : IDailyPlanQueries
{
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

    public Task<string?> ReadDueMeaningAsync(
        Guid learnerId,
        PlanCandidate target,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        (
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

    public Task<string?> ReadNewMeaningAsync(
        Guid entryId,
        CancellationToken ct
    ) =>
        AuthoredVocabulary
            .Active(db)
            .Where(entry => entry.Id == entryId)
            .Select(entry => entry.Meaning)
            .SingleOrDefaultAsync(ct);

    public Task<DateTimeOffset?> ReadAssignmentTimeAsync(
        Guid learnerId,
        Guid assignmentId,
        CancellationToken ct
    ) =>
        TeacherAssignmentQueries
            .Own(db, learnerId)
            .Where(assignment => assignment.Id == assignmentId)
            .Select(assignment => (DateTimeOffset?)assignment.AssignedAt)
            .SingleAsync(ct);

    public Task<Guid?> FindOpenSessionAsync(
        Guid learnerId,
        PlanCandidate target,
        DateTimeOffset? assignedAt,
        CancellationToken ct
    ) =>
        OpenSessions(learnerId)
            .Where(session =>
                (assignedAt == null || session.StartedAt >= assignedAt)
                && session.CourseVersionId == target.CourseVersionId
                && session.LessonId == target.LessonId
                && (
                    target.Kind != PlanTaskKind.Resume
                    || session.Id == target.TargetId
                )
            )
            .Select(session => (Guid?)session.Id)
            .FirstOrDefaultAsync(ct);

    public Task<Guid?> FindEnrollmentAsync(
        Guid learnerId,
        Guid? versionId,
        CancellationToken ct
    ) =>
        Owned(learnerId)
            .Where(enrollment =>
                enrollment.CourseVersionId == versionId
                && enrollment.Status != EnrollmentStatus.Withdrawn
            )
            .Select(enrollment => (Guid?)enrollment.Id)
            .SingleOrDefaultAsync(ct);

    public async Task<PlanTask[]> ProjectAsync(
        DailyPlanState row,
        DateTimeOffset now,
        CancellationToken ct,
        Guid? taskId = null
    )
    {
        var output = new List<PlanTask>();
        foreach (
            var batch in row
                .Selection.Tasks.Where(t => taskId is null || t.Id == taskId)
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

            var reviews = await db.Set<VocabularyReviewLog>()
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

    public async IAsyncEnumerable<PlanCandidate> CandidatesAsync(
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
