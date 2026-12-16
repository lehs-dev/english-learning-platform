using EStudy.Domain.Curricula;
using EStudy.Domain.Learning;

namespace EStudy.Domain.Engagement;

// One learner and one plan window. Completions arrive ordered by time then ID.
public sealed class PlanTaskFacts
{
    public (
        Guid AssignmentId,
        Guid SessionId,
        DateTimeOffset CompletedAt
    )[] AssignmentCompletions { get; init; } = [];
    public TeacherAssignment[] Assignments { get; init; } = [];
    public (
        Guid Id,
        Guid VocabularyId,
        Guid? PreviousRevision,
        DateTimeOffset ReviewedAt
    )[] Reviews { get; init; } = [];
    public HashSet<(Guid Id, Guid Revision)> Due { get; init; } = [];
    public (
        Guid Id,
        Guid EntryId,
        DateTimeOffset AddedAt
    )[] Added { get; init; } = [];
    public (
        Guid Id,
        Guid VersionId,
        Guid LessonId,
        DateTimeOffset CompletedAt
    )[] Completed { get; init; } = [];
    public (
        Guid Id,
        Guid VersionId,
        Guid LessonId,
        Guid EnrollmentId,
        DateTimeOffset StartedAt
    )[] Open { get; init; } = [];
    public CurriculumItem[] Selected { get; init; } = [];
    public (
        Guid LessonId,
        Guid VersionId,
        bool Grammar,
        bool Current
    )[] Lessons { get; init; } = [];
    public Enrollment[] Enrollments { get; init; } = [];
    public HashSet<(Guid ItemId, Guid EntryId)> Entries { get; init; } = [];

    public (PlanTask Task, Guid? OpenSessionId, Guid? EnrollmentId) Project(
        PlanTask task,
        DateTimeOffset endUtc
    )
    {
        if (task.IsTerminal())
            return (task, null, null);
        var target = task.Target;
        if (Completion(task, endUtc) is Guid completionFactId)
            return (
                task with
                {
                    Status = "Completed",
                    CompletionFactId = completionFactId,
                    Reason = null,
                },
                null,
                null
            );

        var curriculum = Selected.SingleOrDefault(item =>
            item.Id == target.CurriculumItemId
            && item.CurriculumVersionId == target.CurriculumVersionId
            && item.ChapterId == target.ChapterId
        );
        var assignment = Assignments.SingleOrDefault(row =>
            row.Id == target.TargetId
            && row.EnrollmentId == target.EnrollmentId
            && row.CourseVersionId == target.CourseVersionId
            && row.LessonId == target.LessonId
        );
        var enrollment = Enrollments.SingleOrDefault(row =>
            row.CourseVersionId == target.CourseVersionId
        );
        var openId = Open.Where(session =>
                session.VersionId == target.CourseVersionId
                && session.LessonId == target.LessonId
                && (
                    target.Kind != PlanTaskKind.Resume
                    || session.Id == target.TargetId
                        && session.EnrollmentId == target.EnrollmentId
                )
                && (
                    target.Kind != PlanTaskKind.Assignment
                    || assignment != null
                        && session.EnrollmentId == assignment.EnrollmentId
                        && session.StartedAt >= assignment.AssignedAt
                )
            )
            .Select(session => (Guid?)session.Id)
            .FirstOrDefault();
        var allowed = target.Kind switch
        {
            PlanTaskKind.DueReview => target.CycleRevision is Guid revision
                && Due.Contains((target.TargetId, revision)),
            PlanTaskKind.NewVocabulary => curriculum != null
                && Entries.Contains((curriculum.Id, target.TargetId))
                && !Added.Any(row => row.EntryId == target.TargetId),
            PlanTaskKind.Resume => openId.HasValue,
            PlanTaskKind.Assignment => assignment != null,
            PlanTaskKind.CurriculumLesson or PlanTaskKind.EnrollmentLesson =>
                CanStudy(target, curriculum, enrollment),
            _ => false,
        };
        if (!allowed)
            return (
                task with
                {
                    Status = "Unavailable",
                    Reason = "resource_unavailable",
                },
                null,
                null
            );
        var activeEnrollmentId =
            enrollment?.Status == EnrollmentStatus.Withdrawn
                ? null
                : enrollment?.Id;
        return (
            task with
            {
                Status = openId.HasValue ? "InProgress" : "Pending",
                Reason = null,
            },
            openId,
            activeEnrollmentId
        );
    }

    private bool CanStudy(
        PlanCandidate target,
        CurriculumItem? curriculum,
        Enrollment? enrollment
    )
    {
        var lesson = Lessons.SingleOrDefault(row =>
            row.VersionId == target.CourseVersionId
            && row.LessonId == target.LessonId
        );
        if (lesson == default)
            return false;
        if (
            target.CurriculumItemId.HasValue
            && (
                curriculum is null
                || curriculum.CourseVersionId != target.CourseVersionId
                || curriculum.LessonId != target.LessonId
                || curriculum.Kind == CurriculumResourceKind.GrammarLesson
                    && !lesson.Grammar
            )
        )
            return false;
        return enrollment is null
            ? target.Kind == PlanTaskKind.CurriculumLesson && lesson.Current
            : enrollment.Status != EnrollmentStatus.Withdrawn
                && (
                    !target.EnrollmentId.HasValue
                    || target.EnrollmentId == enrollment.Id
                );
    }

    private Guid? Completion(PlanTask task, DateTimeOffset endUtc)
    {
        var target = task.Target;
        bool InWindow(DateTimeOffset at) => at >= task.AddedAt && at < endUtc;
        return target.Kind switch
        {
            PlanTaskKind.Assignment => AssignmentCompletions
                .Where(row =>
                    row.AssignmentId == target.TargetId
                    && InWindow(row.CompletedAt)
                )
                .Select(row => (Guid?)row.SessionId)
                .FirstOrDefault(),
            PlanTaskKind.DueReview => Reviews
                .Where(row =>
                    row.VocabularyId == target.TargetId
                    && row.PreviousRevision == target.CycleRevision
                    && InWindow(row.ReviewedAt)
                )
                .Select(row => (Guid?)row.Id)
                .SingleOrDefault(),
            PlanTaskKind.NewVocabulary => Added
                .Where(row =>
                    row.EntryId == target.TargetId && InWindow(row.AddedAt)
                )
                .Select(row => (Guid?)row.Id)
                .SingleOrDefault(),
            _ => Completed
                .Where(row =>
                    row.VersionId == target.CourseVersionId
                    && row.LessonId == target.LessonId
                    && InWindow(row.CompletedAt)
                    && (
                        target.Kind != PlanTaskKind.Resume
                        || row.Id == target.TargetId
                    )
                )
                .Select(row => (Guid?)row.Id)
                .FirstOrDefault(),
        };
    }
}
