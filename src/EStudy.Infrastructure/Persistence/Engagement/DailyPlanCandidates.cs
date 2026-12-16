using System.Runtime.CompilerServices;
using EStudy.Application.Engagement;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DailyPlanCandidates(StudyDbContext db, DailyPlanData data)
    : IDailyPlanCandidates
{
    private static string LessonScope(Guid version, Guid lesson) =>
        $"lesson:{version:D}:{lesson:D}";

    private async Task<Dictionary<Guid, int?>> DurationsAsync(
        IEnumerable<Guid> lessons,
        CancellationToken ct
    )
    {
        var ids = lessons.Distinct().ToArray();
        if (ids.Length == 0)
            return [];
        var blocks = await db
            .ContentBlocks.AsNoTracking()
            .Where(b => ids.Contains(b.LessonId))
            .Select(b => new { b.LessonId, b.SchemaVersion })
            .ToListAsync(ct);
        return blocks
            .GroupBy(b => b.LessonId)
            .ToDictionary(
                group => group.Key,
                group =>
                    PlanDurationV1.Lesson(
                        group.Select(block =>
                            PlanDurationV1.Activity(block.SchemaVersion)
                        )
                    )
            );
    }

    // Materialize the page before issuing its detail query on the same context.
    private static async IAsyncEnumerable<List<T>> Pages<T>(
        IOrderedQueryable<T> query,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        const int size = 128;
        for (var offset = 0; ; offset += size)
        {
            var page = await query.Skip(offset).Take(size).ToListAsync(ct);
            if (page.Count != 0)
                yield return page;
            if (page.Count < size)
                yield break;
        }
    }

    public async IAsyncEnumerable<PlanCandidate> ResumesAsync(
        Guid learnerId,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        var open = data.OpenSessions(learnerId)
            .OrderByDescending(s => s.LastActivityAt)
            .ThenBy(s => s.Id);
        await foreach (var page in Pages(open, ct))
        {
            var ids = page.Select(session => session.Id).ToArray();
            var remaining = await (
                from activity in db.Set<SessionActivity>()
                join session in db.Sessions
                    on activity.SessionId equals session.Id
                where
                    ids.Contains(activity.SessionId)
                    && (
                        activity.Type == BlockType.Instruction
                            ? activity.AcknowledgedAt == null
                                && (
                                    activity.RequiresAcknowledgment
                                    || activity.Position > session.Cursor
                                )
                            : !db.AnswerSubmissions.Any(answer =>
                                answer.SessionId == activity.SessionId
                                && answer.ExerciseId == activity.ExerciseId
                            )
                    )
                select new { activity.SessionId, activity.SchemaVersion }
            ).ToListAsync(ct);
            var schemas = remaining.ToLookup(
                a => a.SessionId,
                a => a.SchemaVersion
            );
            foreach (var session in page)
            {
                var seconds = session.SnapshotVersion
                    is 1
                        or Session.CourseLessonSnapshotVersion
                    ? PlanDurationV1.Lesson(
                        schemas[session.Id]
                            .Select(schema => PlanDurationV1.Activity(schema))
                    )
                    : null;
                yield return new(
                    PlanTaskKind.Resume,
                    LessonScope(session.CourseVersionId, session.LessonId),
                    session.LessonTitle,
                    seconds,
                    session.Id,
                    session.CourseVersionId,
                    session.LessonId,
                    session.EnrollmentId
                );
            }
        }
    }

    public async IAsyncEnumerable<PlanCandidate> AssignmentsAsync(
        Guid learnerId,
        DateTimeOffset endUtc,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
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
            var page in Pages(
                dueAssignments
                    .OrderBy(x => x.Assignment.DueAt)
                    .ThenBy(x => x.Assignment.Id),
                ct
            )
        )
        {
            var durations = await DurationsAsync(
                page.Select(row => row.Assignment.LessonId),
                ct
            );
            foreach (var item in page)
            {
                var assignment = item.Assignment;
                yield return new(
                    PlanTaskKind.Assignment,
                    LessonScope(
                        assignment.CourseVersionId,
                        assignment.LessonId
                    ),
                    item.Title,
                    durations.GetValueOrDefault(assignment.LessonId),
                    assignment.Id,
                    assignment.CourseVersionId,
                    assignment.LessonId,
                    assignment.EnrollmentId
                );
            }
        }
    }

    public async IAsyncEnumerable<PlanCandidate> DueReviewsAsync(
        Guid learnerId,
        DateTimeOffset now,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        var due =
            from item in data.Bank(learnerId)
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
            var page in Pages(
                due.OrderBy(x => x.DueAt)
                    .ThenBy(x => x.EntryId)
                    .ThenBy(x => x.Id),
                ct
            )
        )
        foreach (var item in page)
            yield return new(
                PlanTaskKind.DueReview,
                $"review:{item.Id:D}:{item.Revision:D}",
                item.DisplayTerm,
                PlanDurationV1.DueReviewSeconds,
                item.Id,
                CycleRevision: item.Revision
            );
    }

    public async IAsyncEnumerable<PlanCandidate> CurriculumAsync(
        Guid learnerId,
        DateTimeOffset now,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        var selected = data.SelectedItems(learnerId, now);
        var complete = data.CompletedSessions(learnerId);
        var enrollments = data.Owned(learnerId);
        var resources =
            from item in selected
            join chapter in db.Set<CurriculumChapter>()
                on item.ChapterId equals chapter.Id
            select new { Item = item, ChapterPosition = chapter.Position };
        await foreach (
            var page in Pages(
                resources
                    .OrderBy(x => x.ChapterPosition)
                    .ThenBy(x => x.Item.Position)
                    .ThenBy(x => x.Item.Id),
                ct
            )
        )
        {
            var ids = page.Select(x => x.Item.Id).ToArray();
            var lessons = await (
                from item in selected
                join version in data.AvailableVersions
                    on item.CourseVersionId equals version.Id
                from lesson in version.Lessons
                from enrollment in enrollments
                    .Where(e => e.CourseVersionId == version.Id)
                    .DefaultIfEmpty()
                where
                    ids.Contains(item.Id)
                    && item.Kind != CurriculumResourceKind.VocabularyGroup
                    && lesson.Id == item.LessonId
                    && !complete.Any(s =>
                        s.CourseVersionId == version.Id
                        && s.LessonId == lesson.Id
                    )
                    && (
                        item.Kind != CurriculumResourceKind.GrammarLesson
                        || version.Topics.Any(t => t.Slug == "grammar")
                    )
                    && (
                        enrollment != null
                            ? enrollment.Status != EnrollmentStatus.Withdrawn
                            : db.Set<PublicationWindow>()
                                .Any(w =>
                                    w.CourseVersionId == version.Id
                                    && w.EndedAt == null
                                )
                    )
                select new
                {
                    item.Id,
                    LessonId = lesson.Id,
                    VersionId = version.Id,
                    lesson.Title,
                    EnrollmentId = (Guid?)enrollment.Id,
                }
            ).ToDictionaryAsync(x => x.Id, ct);
            var durations = await DurationsAsync(
                lessons.Values.Select(row => row.LessonId),
                ct
            );
            foreach (var resource in page)
            {
                var item = resource.Item;
                if (item.Kind == CurriculumResourceKind.VocabularyGroup)
                {
                    await foreach (
                        var word in VocabularyAsync(learnerId, item, ct)
                    )
                        yield return word;
                }
                else if (lessons.TryGetValue(item.Id, out var lesson))
                {
                    yield return new(
                        PlanTaskKind.CurriculumLesson,
                        LessonScope(lesson.VersionId, lesson.LessonId),
                        lesson.Title,
                        durations.GetValueOrDefault(lesson.LessonId),
                        lesson.LessonId,
                        lesson.VersionId,
                        lesson.LessonId,
                        lesson.EnrollmentId,
                        CurriculumVersionId: item.CurriculumVersionId,
                        ChapterId: item.ChapterId,
                        CurriculumItemId: item.Id
                    );
                }
            }
        }
    }

    private async IAsyncEnumerable<PlanCandidate> VocabularyAsync(
        Guid learnerId,
        CurriculumItem item,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        var entries =
            from vg in db.Set<VocabularyGroupRow>().AsNoTracking()
            join collection in db.Set<VocabularyCollectionRow>().AsNoTracking()
                on vg.CollectionId equals collection.Id
            join membership in db.Set<VocabularyGroupEntryRow>().AsNoTracking()
                on vg.Id equals membership.GroupId
            join entry in AuthoredVocabulary.Active(db)
                on membership.EntryId equals entry.Id
            where
                vg.Id == item.VocabularyGroupId
                && collection.Id == item.VocabularyCollectionId
                && collection.IsPublished
                && entry.LanguageCode == "en"
                && !data.Bank(learnerId).Any(v => v.EntryId == entry.Id)
            select new
            {
                entry.Id,
                entry.DisplayTerm,
                membership.Position,
            };
        await foreach (
            var page in Pages(
                entries.OrderBy(x => x.Position).ThenBy(x => x.Id),
                ct
            )
        )
        foreach (var entry in page)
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
    }

    public async IAsyncEnumerable<PlanCandidate> EnrollmentLessonsAsync(
        Guid learnerId,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        var sessions = data.OwnedSessions(learnerId);
        var complete = data.CompletedSessions(learnerId);
        var lessons =
            from enrollment in data.Owned(learnerId)
            join version in data.AvailableVersions
                on enrollment.CourseVersionId equals version.Id
            from lesson in version.Lessons
            join section in db.Sections on lesson.SectionId equals section.Id
            where
                enrollment.Status != EnrollmentStatus.Withdrawn
                && !complete.Any(s =>
                    s.CourseVersionId == version.Id && s.LessonId == lesson.Id
                )
            select new
            {
                EnrollmentId = enrollment.Id,
                enrollment.EnrolledAt,
                VersionId = version.Id,
                LessonId = lesson.Id,
                lesson.Title,
                SectionPosition = section.Position,
                lesson.Position,
                LastActivity = sessions
                    .Where(s => s.EnrollmentId == enrollment.Id)
                    .Max(s => (DateTimeOffset?)s.LastActivityAt),
            };
        var ordered = lessons
            .OrderByDescending(row => row.LastActivity)
            .ThenByDescending(row => row.EnrolledAt)
            .ThenBy(row => row.EnrollmentId)
            .ThenBy(row => row.SectionPosition)
            .ThenBy(row => row.Position)
            .ThenBy(row => row.LessonId);
        await foreach (var page in Pages(ordered, ct))
        {
            var durations = await DurationsAsync(
                page.Select(row => row.LessonId),
                ct
            );
            foreach (var lesson in page)
                yield return new(
                    PlanTaskKind.EnrollmentLesson,
                    LessonScope(lesson.VersionId, lesson.LessonId),
                    lesson.Title,
                    durations.GetValueOrDefault(lesson.LessonId),
                    lesson.LessonId,
                    lesson.VersionId,
                    lesson.LessonId,
                    lesson.EnrollmentId
                );
        }
    }
}
