using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class LessonCompletionStore(
    StudyDbContext db,
    IUnitOfWork unitOfWork,
    StudyDayStore studyDays,
    CoursePublicationStore publications
) : ILessonCompletionUnitOfWork
{
    public async Task CommitAsync(
        Guid learnerId,
        Session completed,
        ObservedStudyInterval? interval,
        CancellationToken ct
    )
    {
        if (
            completed.Status != SessionStatus.Completed
            || completed.CompletedAt is not { } at
            || completed.Completion is null
        )
            throw new InvalidOperationException(
                "A finalized session is required."
            );

        await using var transaction = await studyDays.BeginCourseActivityAsync(
            learnerId,
            completed,
            at,
            ct
        );
        if (interval is not null)
        {
            studyDays.StageSessionObservation(completed, interval, at);
            await studyDays.StageIntervalAsync(learnerId, interval, at, ct);
        }
        var day = await studyDays.StageDayAsync(learnerId, at, ct);
        day.QualifyFromCompletion(completed.Id, at);

        var logicalLessonId = await db.Set<Lesson>()
            .AsNoTracking()
            .Where(lesson =>
                lesson.Id == completed.LessonId
                && EF.Property<Guid>(lesson, "CourseVersionId")
                    == completed.CourseVersionId
            )
            .Select(lesson => lesson.LogicalId)
            .SingleOrDefaultAsync(ct);
        if (logicalLessonId is { } knownId && knownId != Guid.Empty)
        {
            await StageLessonAwardsAsync(learnerId, completed, at, knownId, ct);
            await StageSectionAwardAsync(learnerId, completed, at, knownId, ct);
        }

        await unitOfWork.CommitAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<CompletionXpDto>> ReadXpAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    )
    {
        var awards = await db.Set<XpLedgerEntry>()
            .AsNoTracking()
            .Where(row =>
                row.LearnerId == learnerId && row.SessionId == sessionId
            )
            .OrderBy(row => row.Kind)
            .Select(row => new { row.Kind, row.Delta })
            .ToListAsync(ct);
        return awards
            .Select(row => new CompletionXpDto(row.Kind.ToString(), row.Delta))
            .ToArray();
    }

    private async Task StageSectionAwardAsync(
        Guid learnerId,
        Session completed,
        DateTimeOffset at,
        Guid logicalLessonId,
        CancellationToken ct
    )
    {
        // All lessons are required in the current content model. Composition
        // changes under the same logical section are not yet approved for XP.
        var target = await (
            from lesson in db.Set<Lesson>().AsNoTracking()
            join section in db.Sections.AsNoTracking()
                on lesson.SectionId equals section.Id
            join version in db.CourseVersions.AsNoTracking()
                on EF.Property<Guid>(
                    lesson,
                    "CourseVersionId"
                ) equals version.Id
            where
                lesson.Id == completed.LessonId
                && version.Id == completed.CourseVersionId
                && EF.Property<Guid>(section, "CourseVersionId") == version.Id
            select new { section.LogicalId, version.CourseId }
        ).SingleOrDefaultAsync(ct);
        if (target?.LogicalId is not Guid sectionId || sectionId == Guid.Empty)
            return;
        // Serialize composition eligibility with publication and takedown in the same transaction.
        await publications.AcquireAsync(
            target.CourseId,
            PublicationLock.Shared,
            ct
        );
        var versions = db
            .CourseVersions.AsNoTracking()
            .Where(v =>
                v.CourseId == target.CourseId
                && v.Status == PublicationStatus.Published
            );
        // Unknown historical section/lesson provenance could conceal a prior
        // first completion. Fail closed instead of inventing historical awards.
        if (
            await db.Sections.AnyAsync(
                s =>
                    versions.Any(v =>
                        v.Id == EF.Property<Guid>(s, "CourseVersionId")
                    ) && (s.LogicalId == null || s.LogicalId == Guid.Empty),
                ct
            )
            || await db.Set<Lesson>()
                .AnyAsync(
                    l =>
                        versions.Any(v =>
                            v.Id == EF.Property<Guid>(l, "CourseVersionId")
                        ) && (l.LogicalId == null || l.LogicalId == Guid.Empty),
                    ct
                )
        )
            return;
        var occurrences = await db
            .Sections.AsNoTracking()
            .Where(s =>
                s.LogicalId == sectionId
                && versions.Any(v =>
                    v.Id == EF.Property<Guid>(s, "CourseVersionId")
                )
            )
            .Select(s => new
            {
                s.Id,
                VersionId = EF.Property<Guid>(s, "CourseVersionId"),
            })
            .ToListAsync(ct);
        if (!occurrences.Any(s => s.VersionId == completed.CourseVersionId))
            return;
        var physicalIds = occurrences.Select(s => s.Id).ToArray();
        var members = await db.Set<Lesson>()
            .AsNoTracking()
            .Where(l => physicalIds.Contains(l.SectionId))
            .Select(l => new { l.SectionId, l.LogicalId })
            .ToListAsync(ct);
        if (members.Any(l => l.LogicalId is null || l.LogicalId == Guid.Empty))
            return;
        var current = occurrences.Single(s =>
            s.VersionId == completed.CourseVersionId
        );
        var required = members
            .Where(l => l.SectionId == current.Id)
            .Select(l => l.LogicalId!.Value)
            .ToHashSet();
        if (
            required.Count == 0
            || !required.Contains(logicalLessonId)
            || occurrences.Any(s =>
                !required.SetEquals(
                    members
                        .Where(l => l.SectionId == s.Id)
                        .Select(l => l.LogicalId!.Value)
                )
            )
        )
            return;
        var key = XpGrant.SectionCompleted(sectionId);
        if (
            await db.Set<XpLedgerEntry>()
                .AnyAsync(
                    x =>
                        x.LearnerId == learnerId
                        && x.SourceKey == key.SourceKey,
                    ct
                )
        )
            return;
        var requiredIds = required.ToArray();
        var prior = await (
            from session in db.Sessions.AsNoTracking()
            join enrollment in db.Enrollments.AsNoTracking()
                on session.EnrollmentId equals enrollment.Id
            join lesson in db.Set<Lesson>().AsNoTracking()
                on session.LessonId equals lesson.Id
            where
                enrollment.UserId == learnerId
                && enrollment.CourseVersionId == session.CourseVersionId
                && EF.Property<Guid>(lesson, "CourseVersionId")
                    == session.CourseVersionId
                && versions.Any(v => v.Id == session.CourseVersionId)
                && lesson.LogicalId.HasValue
                && requiredIds.Contains(lesson.LogicalId.Value)
                && session.Status == SessionStatus.Completed
                && session.Completion != null
            select lesson.LogicalId!.Value
        )
            .Distinct()
            .ToListAsync(ct);
        // No backfill: only a newly committed fact that crosses the boundary.
        if (
            !required.All(prior.Contains)
            && required.All(id => id == logicalLessonId || prior.Contains(id))
        )
            db.Set<XpLedgerEntry>().Add(new(learnerId, key, completed.Id, at));
    }

    private async Task StageLessonAwardsAsync(
        Guid learnerId,
        Session completed,
        DateTimeOffset at,
        Guid logicalLessonId,
        CancellationToken ct
    )
    {
        var history =
            from session in db.Sessions.AsNoTracking()
            join enrollment in db.Enrollments.AsNoTracking()
                on session.EnrollmentId equals enrollment.Id
            join lesson in db.Set<Lesson>().AsNoTracking()
                on session.LessonId equals lesson.Id
            where
                enrollment.UserId == learnerId
                && session.CourseVersionId == enrollment.CourseVersionId
                && EF.Property<Guid>(lesson, "CourseVersionId")
                    == session.CourseVersionId
                && lesson.LogicalId == logicalLessonId
                && session.Status == SessionStatus.Completed
                && session.Completion != null
            select session;

        // Prior completions establish first-use eligibility without creating backdated grants.
        if (!await history.AnyAsync(ct))
            db.Set<XpLedgerEntry>()
                .Add(
                    new(
                        learnerId,
                        XpGrant.LessonCompleted(logicalLessonId),
                        completed.Id,
                        at
                    )
                );
        if (
            XpGrant.LessonPerfect(logicalLessonId, completed.IsPerfect)
                is { } perfect
            && !await history.AnyAsync(
                session =>
                    session.Completion!.MaxPoints > 0
                    && session.Completion.EarnedPoints
                        == session.Completion.MaxPoints
                    && !db.Set<SessionAssistance>()
                        .Any(assistance =>
                            assistance.SessionId == session.Id
                            && assistance.Kind == AssistanceKind.Reveal
                        ),
                ct
            )
        )
            db.Set<XpLedgerEntry>()
                .Add(new(learnerId, perfect, completed.Id, at));
    }
}
