using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlTeacherAssignmentStore(
    StudyDbContext db,
    TimeProvider clock
) : ITeacherAssignmentStore
{
    private const int Size = TeacherGuidanceSql.Size;
    private DbSet<TeacherAssignment> Assignments => db.Set<TeacherAssignment>();

    public Task<LearningRelationship?> FindRelationshipAsync(
        Guid relationshipId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    ) =>
        teacher
            ? TeacherAssignmentQueries
                .Active(db)
                .SingleOrDefaultAsync(
                    relation =>
                        relation.Id == relationshipId
                        && relation.TeacherId == actorId,
                    ct
                )
            : db.Set<LearningRelationship>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    relation =>
                        relation.Id == relationshipId
                        && relation.LearnerId == actorId,
                    ct
                );

    public Task<Guid> ReadCourseIdAsync(Guid versionId, CancellationToken ct) =>
        db
            .CourseVersions.Where(version => version.Id == versionId)
            .Select(version => version.CourseId)
            .SingleAsync(ct);

    public Task<bool> IsActiveRelationshipAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    ) =>
        TeacherAssignmentQueries
            .Active(db)
            .AnyAsync(
                relation =>
                    relation.Id == relationshipId
                    && relation.TeacherId == teacherId,
                ct
            );

    public async Task<GuidedPage<AssignmentView>> ReadPageAsync(
        LearningRelationship relation,
        int page,
        bool teacher,
        CancellationToken ct
    )
    {
        var query = Assignments
            .AsNoTracking()
            .Where(a => a.RelationshipId == relation.Id);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(a => a.AssignedAt)
            .ThenBy(a => a.Id)
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        var views = await AssignmentViewsAsync(relation, rows, teacher, ct);
        return new(views, total, page, Size);
    }

    public Task<TeacherAssignment?> FindPredecessorAsync(
        Guid assignmentId,
        Guid relationshipId,
        Guid lessonId,
        CancellationToken ct
    ) =>
        Assignments
            .AsNoTracking()
            .SingleOrDefaultAsync(
                assignment =>
                    assignment.Id == assignmentId
                    && assignment.RelationshipId == relationshipId
                    && assignment.LessonId == lessonId,
                ct
            );

    public Task<TeacherAssignment?> FindReplayAsync(
        Guid requestId,
        CancellationToken ct
    ) =>
        Assignments
            .AsNoTracking()
            .SingleOrDefaultAsync(assignment => assignment.Id == requestId, ct);

    public Task<bool> ExistsAsync(
        Guid relationshipId,
        Guid lessonId,
        Guid? previousAssignmentId,
        CancellationToken ct
    ) =>
        Assignments.AnyAsync(
            assignment =>
                assignment.RelationshipId == relationshipId
                && assignment.LessonId == lessonId
                && assignment.PreviousAssignmentId == previousAssignmentId,
            ct
        );

    public Task<bool> LessonExistsAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    ) =>
        db.Set<Lesson>()
            .AnyAsync(
                lesson =>
                    lesson.Id == lessonId
                    && EF.Property<Guid>(lesson, "CourseVersionId")
                        == versionId,
                ct
            );

    public Task<bool> LessonHasExerciseAsync(
        Guid lessonId,
        CancellationToken ct
    ) =>
        db.ContentBlocks.AnyAsync(
            block =>
                block.LessonId == lessonId
                && block.Type == BlockType.Exercise
                && block.Exercise != null,
            ct
        );

    public void Add(TeacherAssignment assignment) =>
        Assignments.Add(assignment);

    public Task<TeacherAssignment?> FindOwnedAsync(
        Guid assignmentId,
        Guid relationshipId,
        CancellationToken ct
    ) =>
        Assignments.SingleOrDefaultAsync(
            assignment =>
                assignment.Id == assignmentId
                && assignment.RelationshipId == relationshipId,
            ct
        );

    public Task<bool> HasCompletionAsync(
        Guid assignmentId,
        CancellationToken ct
    ) =>
        TeacherAssignmentQueries
            .Facts(
                db,
                Assignments
                    .AsNoTracking()
                    .Where(assignment => assignment.Id == assignmentId)
            )
            .AnyAsync(ct);

    public async Task<AssignmentView> ReadViewAsync(
        LearningRelationship relationship,
        TeacherAssignment assignment,
        bool teacher,
        CancellationToken ct
    ) =>
        (await AssignmentViewsAsync(relationship, [assignment], teacher, ct))[
            0
        ];

    private async Task<AssignmentView[]> AssignmentViewsAsync(
        LearningRelationship relation,
        TeacherAssignment[] rows,
        bool teacher,
        CancellationToken ct
    )
    {
        var ids = rows.Select(a => a.Id).ToArray();
        var lessons = rows.Select(a => a.LessonId).Distinct().ToArray();
        var blocked = await db.Set<CourseVersionAccessBlock>()
            .AnyAsync(b => b.CourseVersionId == relation.CourseVersionId, ct);
        var active = await TeacherAssignmentQueries
            .Active(db)
            .AnyAsync(r => r.Id == relation.Id, ct);
        var titles = blocked
            ? new Dictionary<Guid, string>()
            : await db.Set<Lesson>()
                .AsNoTracking()
                .Where(l =>
                    lessons.Contains(l.Id)
                    && EF.Property<Guid>(l, "CourseVersionId")
                        == relation.CourseVersionId
                )
                .ToDictionaryAsync(l => l.Id, l => l.Title, ct);
        var facts = await TeacherAssignmentQueries
            .Facts(
                db,
                Assignments.AsNoTracking().Where(a => ids.Contains(a.Id))
            )
            .OrderBy(f => f.CompletedAt)
            .ThenBy(f => f.SessionId)
            .ToArrayAsync(ct);
        var byAssignment = facts.ToLookup(f => f.AssignmentId);
        var now = clock.GetUtcNow();
        return rows.Select(a =>
            {
                var fact = byAssignment[a.Id].FirstOrDefault();
                var available = active && a.CancelledAt == null;
                var status =
                    a.CancelledAt.HasValue ? "Cancelled"
                    : fact is not null
                        ? (a.IsLate(fact.CompletedAt) ? "Late" : "Completed")
                    : !available ? "Unavailable"
                    : a.DueAt.HasValue && now > a.DueAt.Value ? "Overdue"
                    : "Pending";
                return new AssignmentView(
                    a.Id,
                    a.RelationshipId,
                    a.LessonId,
                    titles.GetValueOrDefault(a.LessonId, "Unavailable"),
                    a.Instructions,
                    a.AssignedAt,
                    a.DueAt,
                    a.RequirePass,
                    a.Revision,
                    a.PreviousAssignmentId,
                    status,
                    fact?.CompletedAt,
                    teacher ? null : fact?.SessionId,
                    a.CancelledAt,
                    a.CancelReason,
                    a.Feedback,
                    a.FeedbackAt,
                    available
                );
            })
            .ToArray();
    }
}
