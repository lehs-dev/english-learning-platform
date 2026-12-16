using EStudy.Application.Content;
using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlLessonCompletionStore(
    StudyDbContext database,
    CoursePublicationStore publications
) : ILessonCompletionStore
{
    public Task<Guid?> FindLogicalLessonIdAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    ) =>
        database
            .Set<Lesson>()
            .AsNoTracking()
            .Where(lesson =>
                lesson.Id == lessonId
                && EF.Property<Guid>(lesson, "CourseVersionId") == versionId
            )
            .Select(lesson => lesson.LogicalId)
            .SingleOrDefaultAsync(ct);

    public Task<bool> HasPriorCompletionAsync(
        Guid learnerId,
        Guid logicalLessonId,
        CancellationToken ct
    ) => CompletionHistory(learnerId, logicalLessonId).AnyAsync(ct);

    public Task<bool> HasPriorPerfectCompletionAsync(
        Guid learnerId,
        Guid logicalLessonId,
        CancellationToken ct
    ) =>
        CompletionHistory(learnerId, logicalLessonId)
            .AnyAsync(
                session =>
                    session.Completion!.MaxPoints > 0
                    && session.Completion.EarnedPoints
                        == session.Completion.MaxPoints
                    && !database
                        .Set<SessionAssistance>()
                        .Any(assistance =>
                            assistance.SessionId == session.Id
                            && assistance.Kind == AssistanceKind.Reveal
                        ),
                ct
            );

    public Task<CompletionSectionTarget?> FindSectionAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    ) =>
        (
            from lesson in database.Set<Lesson>().AsNoTracking()
            join section in database.Sections.AsNoTracking()
                on lesson.SectionId equals section.Id
            join version in database.CourseVersions.AsNoTracking()
                on EF.Property<Guid>(
                    lesson,
                    "CourseVersionId"
                ) equals version.Id
            where
                lesson.Id == lessonId
                && version.Id == versionId
                && EF.Property<Guid>(section, "CourseVersionId") == version.Id
            select new CompletionSectionTarget(
                version.CourseId,
                section.LogicalId
            )
        ).SingleOrDefaultAsync(ct);

    public Task AcquirePublicationAsync(Guid courseId, CancellationToken ct) =>
        publications.AcquireAsync(courseId, PublicationLock.Shared, ct);

    public async Task<bool> HasUnknownPublishedProvenanceAsync(
        Guid courseId,
        CancellationToken ct
    )
    {
        var versions = PublishedVersions(courseId);
        return await database.Sections.AnyAsync(
                section =>
                    versions.Any(version =>
                        version.Id
                        == EF.Property<Guid>(section, "CourseVersionId")
                    )
                    && (
                        section.LogicalId == null
                        || section.LogicalId == Guid.Empty
                    ),
                ct
            )
            || await database
                .Set<Lesson>()
                .AnyAsync(
                    lesson =>
                        versions.Any(version =>
                            version.Id
                            == EF.Property<Guid>(lesson, "CourseVersionId")
                        )
                        && (
                            lesson.LogicalId == null
                            || lesson.LogicalId == Guid.Empty
                        ),
                    ct
                );
    }

    public async Task<
        IReadOnlyList<CompletionSectionOccurrence>
    > ReadPublishedSectionsAsync(
        Guid courseId,
        Guid logicalSectionId,
        CancellationToken ct
    )
    {
        var versions = PublishedVersions(courseId);
        return await database
            .Sections.AsNoTracking()
            .Where(section =>
                section.LogicalId == logicalSectionId
                && versions.Any(version =>
                    version.Id == EF.Property<Guid>(section, "CourseVersionId")
                )
            )
            .Select(section => new CompletionSectionOccurrence(
                section.Id,
                EF.Property<Guid>(section, "CourseVersionId")
            ))
            .ToListAsync(ct);
    }

    public async Task<
        IReadOnlyList<CompletionSectionMember>
    > ReadSectionMembersAsync(
        IReadOnlyList<Guid> sectionIds,
        CancellationToken ct
    ) =>
        await database
            .Set<Lesson>()
            .AsNoTracking()
            .Where(lesson => sectionIds.Contains(lesson.SectionId))
            .Select(lesson => new CompletionSectionMember(
                lesson.SectionId,
                lesson.LogicalId
            ))
            .ToListAsync(ct);

    public Task<bool> HasAwardAsync(
        Guid learnerId,
        string sourceKey,
        CancellationToken ct
    ) =>
        database
            .Set<XpLedgerEntry>()
            .AnyAsync(
                entry =>
                    entry.LearnerId == learnerId
                    && entry.SourceKey == sourceKey,
                ct
            );

    public async Task<IReadOnlyList<Guid>> ReadCompletedLessonsAsync(
        Guid learnerId,
        Guid courseId,
        IReadOnlyList<Guid> logicalLessonIds,
        CancellationToken ct
    )
    {
        var versions = PublishedVersions(courseId);
        return await (
            from session in database.Sessions.AsNoTracking()
            join enrollment in database.Enrollments.AsNoTracking()
                on session.EnrollmentId equals enrollment.Id
            join lesson in database.Set<Lesson>().AsNoTracking()
                on session.LessonId equals lesson.Id
            where
                enrollment.UserId == learnerId
                && enrollment.CourseVersionId == session.CourseVersionId
                && EF.Property<Guid>(lesson, "CourseVersionId")
                    == session.CourseVersionId
                && versions.Any(version =>
                    version.Id == session.CourseVersionId
                )
                && lesson.LogicalId.HasValue
                && logicalLessonIds.Contains(lesson.LogicalId.Value)
                && session.Status == SessionStatus.Completed
                && session.Completion != null
            select lesson.LogicalId!.Value
        )
            .Distinct()
            .ToListAsync(ct);
    }

    public void AddAward(
        Guid learnerId,
        XpGrant grant,
        Guid sessionId,
        DateTimeOffset at
    ) =>
        database.Set<XpLedgerEntry>().Add(new(learnerId, grant, sessionId, at));

    public async Task<IReadOnlyList<CompletionXpDto>> ReadXpAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    )
    {
        var awards = await database
            .Set<XpLedgerEntry>()
            .AsNoTracking()
            .Where(entry =>
                entry.LearnerId == learnerId && entry.SessionId == sessionId
            )
            .OrderBy(entry => entry.Kind)
            .Select(entry => new { entry.Kind, entry.Delta })
            .ToListAsync(ct);
        return awards
            .Select(entry => new CompletionXpDto(
                entry.Kind.ToString(),
                entry.Delta
            ))
            .ToArray();
    }

    private IQueryable<CourseVersion> PublishedVersions(Guid courseId) =>
        database
            .CourseVersions.AsNoTracking()
            .Where(version =>
                version.CourseId == courseId
                && version.Status == PublicationStatus.Published
            );

    private IQueryable<Session> CompletionHistory(
        Guid learnerId,
        Guid logicalLessonId
    ) =>
        from session in database.Sessions.AsNoTracking()
        join enrollment in database.Enrollments.AsNoTracking()
            on session.EnrollmentId equals enrollment.Id
        join lesson in database.Set<Lesson>().AsNoTracking()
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
}
