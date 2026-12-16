using EStudy.Application.Learning;
using EStudy.Application.Media;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.Media;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlStudyMediaReadStore(StudyDbContext db)
    : IStudyMediaReadStore
{
    public Task<bool> ContentBlockExistsAsync(
        Guid blockId,
        CancellationToken ct
    ) =>
        db
            .ContentBlocks.AsNoTracking()
            .AnyAsync(block => block.Id == blockId, ct);

    public Task<bool> IsVersionBlockedAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        db.Set<CourseVersionAccessBlock>()
            .AnyAsync(x => x.CourseVersionId == versionId, ct);

    public Task<FrozenQuizMedia?> ReadSessionQuizAsync(
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    ) =>
        db.Set<SessionActivity>()
            .AsNoTracking()
            .Where(row =>
                row.SessionId == sessionId
                && row.BlockId == blockId
                && row.Type == BlockType.Exercise
                && row.SchemaVersion == QuizExercise.Version
            )
            .Select(row => new FrozenQuizMedia(
                row.Payload,
                row.AnswerJson,
                row.SchemaVersion
            ))
            .SingleOrDefaultAsync(ct);

    public Task<string?> ReadSessionInstructionAsync(
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    ) =>
        db.Set<SessionActivity>()
            .AsNoTracking()
            .Where(a =>
                a.SessionId == sessionId
                && a.BlockId == blockId
                && a.Type == BlockType.Instruction
            )
            .Select(a => a.Payload)
            .SingleOrDefaultAsync(ct);

    public Task<bool> HasInstructionBlockAsync(
        Guid blockId,
        Guid lessonId,
        CancellationToken ct
    ) =>
        db.ContentBlocks.AnyAsync(
            b =>
                b.Id == blockId
                && b.LessonId == lessonId
                && b.Type == BlockType.Instruction,
            ct
        );

    public Task<bool> HasLessonAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    ) =>
        db.Set<Lesson>()
            .AnyAsync(
                l =>
                    l.Id == lessonId
                    && EF.Property<Guid>(l, "CourseVersionId") == versionId,
                ct
            );

    public Task<VideoAttachment?> ReadAttachmentAsync(
        Guid blockId,
        CancellationToken ct
    ) =>
        db.Set<VideoAttachment>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.BlockId == blockId, ct);

    public async Task<VideoSessionPin?> ReadSessionPinAsync(
        Guid sessionId,
        Guid actorId,
        bool includeCompleted,
        CancellationToken ct
    )
    {
        var row = await (
            from s in db.Sessions.AsNoTracking()
            join e in db.Enrollments.AsNoTracking()
                on s.EnrollmentId equals e.Id
            where
                s.Id == sessionId
                && e.UserId == actorId
                && e.CourseVersionId == s.CourseVersionId
                && e.Status != EnrollmentStatus.Withdrawn
                && (
                    s.Status == SessionStatus.Active
                    || s.Status == SessionStatus.Paused
                    || includeCompleted && s.Status == SessionStatus.Completed
                )
            select new
            {
                s.Id,
                s.EnrollmentId,
                s.CourseVersionId,
                s.LessonId,
                s.Status,
            }
        ).SingleOrDefaultAsync(ct);
        return row is null
            ? null
            : new(
                row.Id,
                row.EnrollmentId,
                row.CourseVersionId,
                row.LessonId,
                row.Status.ToString()
            );
    }

    public async Task<bool> CanReadPublishedAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        await db.CourseVersions.AnyAsync(
            v => v.Id == versionId && v.Status == PublicationStatus.Published,
            ct
        )
        && await db.Set<PublicationWindow>()
            .AnyAsync(p => p.CourseVersionId == versionId, ct)
        && !await db.Set<CourseVersionAccessBlock>()
            .AnyAsync(b => b.CourseVersionId == versionId, ct);
}
