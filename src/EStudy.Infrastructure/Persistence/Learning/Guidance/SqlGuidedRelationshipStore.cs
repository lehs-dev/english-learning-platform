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

internal sealed class SqlGuidedRelationshipStore(
    StudyDbContext db,
    TeacherGuidanceSql scope
) : IGuidedRelationshipStore
{
    private const int Size = TeacherGuidanceSql.Size;
    private DbSet<LearningRelationship> Relations =>
        db.Set<LearningRelationship>();

    public Task<LearningRelationship?> FindForLearnerAsync(
        Guid relationshipId,
        Guid learnerId,
        CancellationToken ct
    ) =>
        Relations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                relation =>
                    relation.Id == relationshipId
                    && relation.LearnerId == learnerId,
                ct
            );

    public Task<bool> HasTransferSuccessorAsync(
        LearningRelationship previous,
        CancellationToken ct
    ) =>
        Relations.AnyAsync(
            relation =>
                relation.EnrollmentId == previous.EnrollmentId
                && relation.Id != previous.Id
                && (
                    relation.EndedAt == null
                    || relation.ActivatedAt >= previous.EndedAt
                ),
            ct
        );

    public Task<bool> IsEnrollmentAvailableAsync(
        Guid enrollmentId,
        Guid learnerId,
        Guid versionId,
        CancellationToken ct
    ) =>
        db.Enrollments.AnyAsync(
            enrollment =>
                enrollment.Id == enrollmentId
                && enrollment.UserId == learnerId
                && enrollment.CourseVersionId == versionId
                && enrollment.Status != EnrollmentStatus.Withdrawn,
            ct
        );

    public Task<bool> IsPublishedVersionAvailableAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        db.CourseVersions.AnyAsync(
            version =>
                version.Id == versionId
                && version.Status == PublicationStatus.Published
                && db.Set<PublicationWindow>()
                    .Any(window => window.CourseVersionId == version.Id)
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id),
            ct
        );

    public Task<GuidedCourseSnapshot> ReadCourseAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        db
            .CourseVersions.AsNoTracking()
            .Where(version => version.Id == versionId)
            .Select(version => new GuidedCourseSnapshot(
                version.Id,
                version.CourseId,
                version.Title
            ))
            .SingleAsync(ct);

    public async Task<GuidedPage<TransferChoice>> ReadTransferChoicesAsync(
        GuidedCourseSnapshot course,
        Guid previousTeacherId,
        int page,
        CancellationToken ct
    )
    {
        var query =
            from offer in scope.PublicOffers()
            join offering in scope.Offerings.AsNoTracking()
                on offer.Id equals offering.Id
            join profile in TeacherAccessQuery.VisibleProfiles(db)
                on offer.ProfileId equals profile.Id
            join snapshot in db.Set<TeacherProfileSnapshot>()
                on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
            where
                offering.CourseId == course.CourseId
                && offering.TeacherId != previousTeacherId
                && snapshot.Outcome == TeacherProfileStatus.Approved
            select new
            {
                offer.Id,
                snapshot.DisplayName,
                offer.Revision,
                offer.HasSeat,
            };
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(x => x.DisplayName)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        return new(
            rows.Select(x => new TransferChoice(
                    x.Id,
                    x.DisplayName,
                    course.Title,
                    course.Id,
                    x.Revision,
                    x.HasSeat
                ))
                .ToArray(),
            total,
            page,
            Size
        );
    }

    public Task<LearningRelationship?> FindJoinReplayAsync(
        Guid requestId,
        CancellationToken ct
    ) =>
        Relations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                relation => relation.JoinRequestId == requestId,
                ct
            );

    public Task<bool> IsVersionOfCourseAsync(
        Guid versionId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.CourseVersions.AnyAsync(
            version => version.Id == versionId && version.CourseId == courseId,
            ct
        );

    public Task<Enrollment> ReadEnrollmentAsync(
        Guid enrollmentId,
        Guid learnerId,
        CancellationToken ct
    ) =>
        db
            .Enrollments.AsNoTracking()
            .SingleAsync(
                enrollment =>
                    enrollment.Id == enrollmentId
                    && enrollment.UserId == learnerId,
                ct
            );

    public Task<LearningRelationship?> FindOpenAsync(
        Guid enrollmentId,
        CancellationToken ct
    ) =>
        Relations.SingleOrDefaultAsync(
            relation =>
                relation.EnrollmentId == enrollmentId
                && relation.EndedAt == null,
            ct
        );

    public Task<bool> IsActiveAsync(
        Guid relationshipId,
        CancellationToken ct
    ) => scope.Active.AnyAsync(relation => relation.Id == relationshipId, ct);

    public void Add(LearningRelationship relationship) =>
        Relations.Add(relationship);

    public Task<GuidedPage<GuidedRelationshipView>> ReadLearnerPageAsync(
        Guid learnerId,
        int page,
        CancellationToken ct
    ) =>
        RelationPageAsync(
            Relations
                .AsNoTracking()
                .Where(relation => relation.LearnerId == learnerId),
            page,
            ct
        );

    public Task<GuidedPage<GuidedRelationshipView>> ReadTeacherPageAsync(
        Guid teacherId,
        int page,
        CancellationToken ct
    ) => RelationPageAsync(scope.ScopedTeacher(teacherId), page, ct);

    public Task<LearningRelationship?> FindScopedAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    ) =>
        scope
            .ScopedTeacher(teacherId)
            .SingleOrDefaultAsync(
                relation => relation.Id == relationshipId,
                ct
            );

    public Task<bool> IsScopedAsync(
        Guid relationshipId,
        Guid teacherId,
        CancellationToken ct
    ) =>
        scope
            .ScopedTeacher(teacherId)
            .AnyAsync(relation => relation.Id == relationshipId, ct);

    public async Task<ScopedTeacherProgress> ReadProgressAsync(
        LearningRelationship relation,
        string courseTitle,
        int page,
        CancellationToken ct
    )
    {
        var lessons =
            from lesson in db.Set<Lesson>().AsNoTracking()
            join section in db.Sections.AsNoTracking()
                on lesson.SectionId equals section.Id
            where
                EF.Property<Guid>(lesson, "CourseVersionId")
                == relation.CourseVersionId
            orderby section.Position, lesson.Position, lesson.Id
            select new { lesson.Id, lesson.Title };
        var total = await lessons.CountAsync(ct);
        var rows = await lessons
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        var ids = rows.Select(l => l.Id).ToArray();
        // Never query unscoped Learner summary, goals, SRS or individual answers.
        // Resuming an old self-learning session does not bring it into consent.
        var sessions = db
            .Sessions.AsNoTracking()
            .Where(s =>
                s.EnrollmentId == relation.EnrollmentId
                && s.CourseVersionId == relation.CourseVersionId
                && s.StartedAt >= relation.ActivatedAt
                && ids.Contains(s.LessonId)
            );
        var completion = await sessions
            .Where(s =>
                s.Status == SessionStatus.Completed && s.Completion != null
            )
            .Select(s => new
            {
                s.LessonId,
                s.CompletedAt,
                s.Completion!.Passed,
                s.Completion.ScorePercent,
            })
            .ToArrayAsync(ct);
        var observations = await (
            from observation in db.Set<SessionStudyObservation>().AsNoTracking()
            join session in sessions on observation.SessionId equals session.Id
            where observation.StartUtc >= relation.ActivatedAt
            select new
            {
                session.LessonId,
                observation.StartUtc,
                observation.EndUtc,
                observation.ObservedAt,
            }
        ).ToArrayAsync(ct);
        var results = completion.ToLookup(x => x.LessonId);
        var intervals = observations.ToLookup(x => x.LessonId);
        var items = rows.Select(row =>
            {
                var scores = results[row.Id].ToArray();
                var times = intervals[row.Id].ToArray();
                var graded = scores.Where(s => s.Passed.HasValue).ToArray();
                var last = scores
                    .Select(s => s.CompletedAt)
                    .Concat(times.Select(t => (DateTimeOffset?)t.ObservedAt))
                    .Max();
                return new ScopedLessonProgress(
                    row.Id,
                    row.Title,
                    scores.Length > 0,
                    graded.Length == 0
                        ? null
                        : graded.Any(s => s.Passed == true),
                    scores.Select(s => s.ScorePercent).Max(),
                    last,
                    ScopedStudyTime.Seconds(
                        times.Select(t => (t.StartUtc, t.EndUtc))
                    )
                );
            })
            .ToArray();
        return new(
            relation.Id,
            relation.Alias,
            courseTitle,
            new(items, total, page, Size)
        );
    }

    public Task<LearningRelationship?> FindOwnedAsync(
        Guid relationshipId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    ) =>
        Relations.SingleOrDefaultAsync(
            relation =>
                relation.Id == relationshipId
                && (teacher ? relation.TeacherId : relation.LearnerId)
                    == actorId,
            ct
        );

    public async Task<GuidedRelationshipView> ReadViewAsync(
        LearningRelationship relationship,
        CancellationToken ct
    ) => (await RelationViewsAsync([relationship], ct))[0];

    private async Task<GuidedPage<GuidedRelationshipView>> RelationPageAsync(
        IQueryable<LearningRelationship> query,
        int page,
        CancellationToken ct
    )
    {
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(r => r.ActivatedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        return new(await RelationViewsAsync(rows, ct), total, page, Size);
    }

    private async Task<GuidedRelationshipView[]> RelationViewsAsync(
        LearningRelationship[] rows,
        CancellationToken ct
    )
    {
        var versionIds = rows.Select(r => r.CourseVersionId)
            .Distinct()
            .ToArray();
        var ids = rows.Select(r => r.Id).ToArray();
        var versions = await db
            .CourseVersions.AsNoTracking()
            .Where(v => versionIds.Contains(v.Id))
            .Select(v => new { v.Id, v.Title })
            .ToDictionaryAsync(v => v.Id, ct);
        var active = (
            await scope
                .Active.Where(r => ids.Contains(r.Id))
                .Select(r => r.Id)
                .ToArrayAsync(ct)
        ).ToHashSet();
        var lessons = await (
            from lesson in db.Set<Lesson>().AsNoTracking()
            join section in db.Sections.AsNoTracking()
                on lesson.SectionId equals section.Id
            let versionId = EF.Property<Guid>(lesson, "CourseVersionId")
            where
                versionIds.Contains(versionId)
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == versionId)
            orderby section.Position, lesson.Position, lesson.Id
            select new
            {
                versionId,
                lesson.Id,
                lesson.Title,
            }
        ).ToArrayAsync(ct);
        var byVersion = lessons.ToLookup(l => l.versionId);
        return rows.Select(r => new GuidedRelationshipView(
                r.Id,
                r.EnrollmentId,
                r.CourseVersionId,
                versions[r.CourseVersionId].Title,
                r.TeacherDisplayName,
                r.Alias,
                r.SharingPolicyVersion,
                r.ActivatedAt,
                r.Revision,
                r.EndKind ?? (active.Contains(r.Id) ? "Active" : "Revoked"),
                r.EndedAt,
                r.EndReason,
                byVersion[r.CourseVersionId]
                    .Select(l => new GuidedLesson(l.Id, l.Title))
                    .ToArray()
            ))
            .ToArray();
    }
}
