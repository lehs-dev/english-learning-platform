using System.Security.Claims;
using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Application.Media;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.Media;
using EStudy.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EStudy.Infrastructure.Persistence;

internal sealed class StudyMediaStore(
    StudyDbContext db,
    DemoMediaPolicy policy,
    IIdentityAccess identity,
    IPrivilegedContentTransaction security,
    ICourseRepository courses,
    CoursePublicationStore publications,
    GovernanceAuthority authority,
    IGovernedAdminRead adminRead,
    IHttpContextAccessor http,
    IOptions<IdentityOptions> identityOptions,
    TimeProvider clock
) : IStudyMedia, IVideoSessionQueries, IVideoPlaybackSource
{
    private MediaBytes? videoBytes;
    private MediaBytes? captionsBytes;

    public Task<bool> EnabledAsync(Actor actor, CancellationToken ct) =>
        Task.FromResult(
            policy.Enabled
                && actor.AccountKind == "Teacher"
                && actor.Has(Permissions.Create)
                && !actor.Has(Permissions.AdminAccess)
        );

    private static void RequireTeacher(Actor actor, Guid expected)
    {
        if (
            expected != actor.Id
            || actor.AccountKind != "Teacher"
            || !actor.Has(Permissions.Create)
            || actor.Has(Permissions.AdminAccess)
        )
            throw GovernanceAuthority.Denied();
    }

    public async Task<MediaAssetView> UploadAsync(
        Actor actor,
        Guid expectedAccountId,
        Guid requestId,
        string? mime,
        Stream body,
        MediaUploadRights declaration,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        RequireTeacher(actor, expectedAccountId);
        if (requestId == Guid.Empty)
            throw new UseCaseException(
                400,
                "media.invalid_request",
                "Request ID is required."
            );
        using var staged = new MemoryStream();
        var buffer = new byte[65536];
        var limit = DemoMediaPolicy.MaxBytes(mime);
        while (true)
        {
            var read = await body.ReadAsync(buffer.AsMemory(), ct);
            if (read == 0)
                break;
            if (read > limit - staged.Length)
                throw new UseCaseException(
                    413,
                    "media.too_large",
                    "Media exceeds Development limit."
                );
            staged.Write(buffer, 0, read);
        }
        if (staged.Length == 0)
            throw new UseCaseException(400, "media.empty", "Media is empty.");
        var verified = await policy.VerifyAsync(
            staged,
            mime,
            decode: false,
            ct
        );
        var rights = policy.RequireRights(
            verified.ContentHash,
            verified.MimeType,
            declaration
        );
        return await security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                RequireTeacher(current, expectedAccountId);
                var key =
                    current.Id.ToString("N") + "/" + requestId.ToString("N");
                var existing = await db.Set<MediaAsset>()
                    .SingleOrDefaultAsync(x => x.ObjectKey == key, ct);
                if (existing is not null)
                {
                    if (
                        existing.OwnerId != current.Id
                        || existing.ContentHash != verified.ContentHash
                        || existing.MimeType != verified.MimeType
                        || existing.ByteLength != verified.ByteLength
                        || existing.LicenseCode != rights.License
                        || existing.LicenseEvidence != rights.Evidence
                        || existing.Attribution != rights.Attribution
                        || !policy.IsApproved(existing)
                    )
                        throw new UseCaseException(
                            409,
                            "media.request_conflict",
                            "Request ID already binds other bytes or rights."
                        );
                    return View(existing);
                }
                var asset = MediaAsset.RegisterPendingScan(
                    Guid.NewGuid(),
                    current.Id,
                    key,
                    verified.ContentHash,
                    verified.MimeType,
                    verified.ByteLength,
                    rights.License,
                    rights.Evidence,
                    rights.Attribution,
                    clock.GetUtcNow(),
                    Guid.NewGuid()
                );
                if (!policy.IsApproved(asset))
                    throw GovernanceAuthority.Denied();
                var payload = await PrivateMediaPayload.CaptureAsync(
                    asset,
                    verified,
                    staged,
                    ct
                );
                db.Set<MediaAsset>().Add(asset);
                db.Set<PrivateMediaPayload>().Add(payload);
                Audit(
                    current.Id,
                    "media.upload",
                    asset.Id,
                    requestId,
                    new { asset.MimeType, asset.ByteLength }
                );
                await db.SaveChangesAsync(ct);
                return View(asset);
            },
            ct
        );
    }

    public async Task<MediaAssetView> ScanAsync(
        Actor actor,
        Guid id,
        MediaRevisionInput input,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        RequireTeacher(actor, input.ExpectedAccountId);
        var pending = await db.Set<MediaAsset>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == actor.Id, ct)
            ?? throw Missing();
        if (pending.Revision != input.Revision)
            throw Stale();
        var clean = false;
        if (
            pending.Status == MediaStatus.PendingScan
            && policy.IsApproved(pending)
        )
        {
            var payload = await db.Set<PrivateMediaPayload>()
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.AssetId == id, ct);
            if (payload?.ReadForScan(pending) is { } bytes)
            {
                try
                {
                    using var media = new MemoryStream(bytes, writable: false);
                    var verified = await policy.VerifyAsync(
                        media,
                        pending.MimeType,
                        decode: true,
                        ct
                    );
                    clean = verified.ContentHash == pending.ContentHash;
                }
                catch (UseCaseException ex)
                    when (ex.Status is 400 or 413 or 415) { }
            }
        }
        return await security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                RequireTeacher(current, input.ExpectedAccountId);
                var asset = await db.Set<MediaAsset>()
                    .SingleOrDefaultAsync(
                        x => x.Id == id && x.OwnerId == current.Id,
                        ct
                    )
                    ?? throw Missing();
                if (asset.Revision != input.Revision)
                    throw Stale();
                if (asset.Status != MediaStatus.PendingScan)
                    return View(asset);
                if (clean && policy.IsApproved(asset))
                    asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid());
                else
                    asset.Quarantine(Guid.NewGuid());
                Audit(
                    current.Id,
                    "media.scan",
                    asset.Id,
                    asset.Revision,
                    new { status = asset.Status.ToString() }
                );
                await db.SaveChangesAsync(ct);
                return View(asset);
            },
            ct
        );
    }

    public Task<CourseDto> AttachAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        VideoAttachInput input,
        CancellationToken ct
    ) => AttachAsync(actor, versionId, null, blockId, input, ct);

    public Task<CourseDto> AddLessonMediaAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid blockId,
        VideoAttachInput input,
        CancellationToken ct
    ) => AttachAsync(actor, versionId, lessonId, blockId, input, ct);

    private Task<CourseDto> AttachAsync(
        Actor actor,
        Guid versionId,
        Guid? lessonId,
        Guid blockId,
        VideoAttachInput input,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                policy.RequireEnabled();
                RequireTeacher(current, input.ExpectedAccountId);
                var courseId = await publications.FindCourseIdAsync(
                    versionId,
                    ct
                ) ?? throw Missing();
                await publications.AcquireAsync(
                    courseId,
                    PublicationLock.Exclusive,
                    ct
                );
                var course = await courses.FindAsync(versionId, ct);
                if (
                    course is null
                    || !await courses.CanAuthorAsync(course, current, ct)
                )
                    throw Missing();
                var kind = input.Kind switch
                {
                    null or "video" => "video",
                    "audio" => "audio",
                    _ => throw new UseCaseException(
                        400,
                        "media.invalid_type",
                        "Chọn video hoặc âm thanh."
                    ),
                };
                var title = input.Title?.Trim();
                if (lessonId is Guid target)
                {
                    if (
                        input.Replace
                        || blockId == Guid.Empty
                        || title is not { Length: >= 1 and <= 160 }
                    )
                        throw new UseCaseException(
                            400,
                            "media.invalid_attachment",
                            "Nhập tên học liệu tối đa 160 ký tự."
                        );
                    var lesson = course.Lessons.SingleOrDefault(row =>
                        row.Id == target
                    ) ?? throw Missing();
                    if (
                        lesson.Blocks.SingleOrDefault(block =>
                            block.Id == blockId
                        ) is
                        { } prior
                    )
                    {
                        if (
                            prior.Video is { } media
                            && media.VideoAssetId == input.VideoAssetId
                            && media.CaptionsAssetId == input.CaptionsAssetId
                            && media.TranscriptAssetId
                                == input.TranscriptAssetId
                            && prior.IsAudio == (kind == "audio")
                        )
                            return CourseProjection.ToDto(course);
                        throw Stale();
                    }
                    if (
                        await db
                            .ContentBlocks.AsNoTracking()
                            .AnyAsync(block => block.Id == blockId, ct)
                    )
                        throw Stale();
                }
                if (course.Revision != input.Revision)
                    throw Stale();
                foreach (
                    var (id, mime) in new[]
                    {
                        ((Guid?)input.VideoAssetId, kind),
                        (input.CaptionsAssetId, "text/vtt"),
                        (input.TranscriptAssetId, "text/plain"),
                    }
                )
                {
                    if (id is not Guid assetId)
                        continue;
                    var asset = await db.Set<MediaAsset>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(x => x.Id == assetId, ct);
                    MediaAccess.RequireOwnerRead(current, asset);
                    if (await ReadyAsync(assetId, mime, ct) is null)
                        throw new UseCaseException(
                            409,
                            "media.not_ready",
                            "Tệp đã chọn chưa đúng loại hoặc chưa sẵn sàng."
                        );
                }
                try
                {
                    if (lessonId is Guid newBlockLesson)
                        course.AddInstructionBlock(
                            newBlockLesson,
                            title!,
                            Guid.NewGuid(),
                            blockId
                        );
                    course.AttachVideo(
                        blockId,
                        input.VideoAssetId,
                        input.CaptionsAssetId,
                        input.TranscriptAssetId,
                        Guid.NewGuid(),
                        kind == "audio",
                        input.Replace
                    );
                    course.RecordContribution(current.Id);
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(
                        ex.Code == "content.not_found" ? 404 : 409,
                        ex.Code,
                        ex.Message
                    );
                }
                Audit(
                    current.Id,
                    input.Replace ? "media.replace" : "media.attach",
                    versionId,
                    course.Revision,
                    new
                    {
                        blockId,
                        lessonId,
                        kind,
                        input.VideoAssetId,
                        input.CaptionsAssetId,
                        input.TranscriptAssetId,
                    }
                );
                await db.SaveChangesAsync(ct);
                return CourseProjection.ToDto(course);
            },
            ct
        );

    public Task<CourseDto> DetachAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        MediaRevisionInput input,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                RequireTeacher(current, input.ExpectedAccountId);
                var course = await courses.FindAsync(versionId, ct);
                if (
                    course is null
                    || !await courses.CanAuthorAsync(course, current, ct)
                )
                    throw Missing();
                await publications.AcquireAsync(
                    course.CourseId,
                    PublicationLock.Exclusive,
                    ct
                );
                if (course.Revision != input.Revision)
                    throw Stale();
                try
                {
                    db.Remove(course.DetachMedia(blockId, Guid.NewGuid()));
                    course.RecordContribution(current.Id);
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(
                        ex.Code == "content.not_found" ? 404 : 409,
                        ex.Code,
                        ex.Message
                    );
                }
                Audit(
                    current.Id,
                    "media.detach",
                    versionId,
                    course.Revision,
                    new { blockId }
                );
                await db.SaveChangesAsync(ct);
                return CourseProjection.ToDto(course);
            },
            ct
        );

    public async Task<MediaAssetView> QuarantineAsync(
        Guid id,
        MediaQuarantineInput input,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.Unpublish,
            true,
            true,
            ct
        );
        if (
            actor.UserId != input.ExpectedAccountId
            || !actor.Scopes.Contains(UserManagementScope.AllTeachers)
            || !actor.Scopes.Contains(UserManagementScope.AllLearners)
        )
            throw GovernanceAuthority.Denied();
        var reason = input.Reason?.Trim();
        if (reason is null || reason.Length is < 1 or > 500)
            throw new UseCaseException(
                400,
                "media.reason_required",
                "Reason required."
            );
        var asset = await db.Set<MediaAsset>()
            .SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw Missing();
        if (asset.Revision != input.Revision)
            throw Stale();
        if (asset.Status != MediaStatus.Quarantined)
        {
            asset.Quarantine(Guid.NewGuid());
            Audit(
                actor.UserId,
                "media.quarantine",
                asset.Id,
                asset.Revision,
                new { reason }
            );
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return View(asset);
    }

    public Task<MediaBytes> OwnerContentAsync(
        Actor actor,
        Guid id,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                policy.RequireEnabled();
                RequireTeacher(current, actor.Id);
                var asset = await db.Set<MediaAsset>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(x => x.Id == id, ct);
                MediaAccess.RequireOwnerRead(current, asset);
                var ready = await ReadyAsync(id, asset!.MimeType, ct)
                    ?? throw Missing();
                return new MediaBytes(ready.Bytes, ready.Asset.MimeType);
            },
            ct
        );

    public async Task RequireOwnedAudioAsync(
        Guid ownerId,
        Guid id,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        if (await ReadyAsync(id, "audio", ct, ownerId) is null)
            throw new UseCaseException(
                409,
                "media.question_audio_unavailable",
                "Chọn tệp âm thanh Ready do bạn tải lên."
            );
    }

    public Task<MediaBytes> ReviewerContentAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        string slot,
        CancellationToken ct
    ) =>
        ReadReviewerBlockAsync(
            actor,
            versionId,
            blockId,
            async block =>
            {
                if (block.Video is not { } attachment)
                    throw Missing();
                var set = await ReadSetAsync(attachment, block.IsAudio, ct)
                    ?? throw Missing();
                return Slot(set, slot);
            },
            ct
        );

    public Task<MediaBytes> ReviewerQuizAudioAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        string questionId,
        CancellationToken ct
    ) =>
        ReadReviewerBlockAsync(
            actor,
            versionId,
            blockId,
            block =>
                ReadQuizAudioAsync(
                    block.Payload,
                    block.Exercise?.AnswerJson,
                    block.SchemaVersion,
                    questionId,
                    ct
                ),
            ct
        );

    private Task<MediaBytes> ReadReviewerBlockAsync(
        Actor actor,
        Guid versionId,
        Guid blockId,
        Func<ContentBlock, Task<MediaBytes>> read,
        CancellationToken ct
    ) =>
        adminRead.ExecuteAsync(
            Permissions.Review,
            false,
            async () =>
            {
                policy.RequireEnabled();
                var current = await identity.GetActorAsync(actor.Id, ct);
                if (
                    current?.AccountKind != "Admin"
                    || !current.Has(Permissions.AdminAccess)
                    || !current.Has(Permissions.Review)
                )
                    throw GovernanceAuthority.Denied();
                var course = await courses.FindAsync(versionId, ct);
                if (
                    course is null
                    || course.Status
                        is not (
                            PublicationStatus.InReview
                            or PublicationStatus.Approved
                        )
                    || !course.IsIndependent(current.Id)
                )
                    throw Missing();
                if (
                    course.Status == PublicationStatus.InReview
                    && course
                        .ReviewRequests.SingleOrDefault(row =>
                            row.Status == ReviewRequestStatus.Open
                        )
                        ?.AssignedReviewerId
                        is Guid assigned
                    && assigned != current.Id
                    && !current.Has(Permissions.AssignRoles)
                )
                    throw Missing();
                if (
                    await courses.FindLinkedAccountAsync(current.Id, ct)
                        is { } linked
                    && !course.IsIndependent(linked)
                )
                    throw Missing();
                await publications.AcquireAsync(
                    course.CourseId,
                    PublicationLock.Shared,
                    ct
                );
                if (
                    await db.Set<CourseVersionAccessBlock>()
                        .AnyAsync(x => x.CourseVersionId == versionId, ct)
                )
                    throw Missing();
                var block = course
                    .Lessons.SelectMany(l => l.Blocks)
                    .SingleOrDefault(b => b.Id == blockId)
                    ?? throw Missing();
                return await read(block);
            },
            ct
        );

    public Task<MediaBytes> DraftQuizAudioAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid revision,
        Guid blockId,
        string questionId,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                policy.RequireEnabled();
                RequireTeacher(current, actor.Id);
                var courseId = await publications.FindCourseIdAsync(
                    versionId,
                    ct
                ) ?? throw Missing();
                await publications.AcquireAsync(
                    courseId,
                    PublicationLock.Shared,
                    ct
                );
                var course = await courses.FindAsync(versionId, ct);
                if (
                    course is null
                    || !await courses.CanAuthorAsync(course, current, ct)
                )
                    throw Missing();
                if (
                    course.Revision != revision
                    || course.Status
                        is not (
                            PublicationStatus.Draft
                            or PublicationStatus.ChangesRequested
                        )
                )
                    throw Stale();
                var block = course
                    .Lessons.SingleOrDefault(lesson => lesson.Id == lessonId)
                    ?.Blocks.SingleOrDefault(row => row.Id == blockId)
                    ?? throw Missing();
                return await ReadQuizAudioAsync(
                    block.Payload,
                    block.Exercise?.AnswerJson,
                    block.SchemaVersion,
                    questionId,
                    ct
                );
            },
            ct
        );

    public async Task<MediaBytes> SessionQuizAudioAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        string questionId,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var current = await RequireCurrentLearnerAsync(actor, ct);
        var pin = await ReadPinAsync(sessionId, current.Id, true, ct)
            ?? throw Missing();
        var courseId = await publications.FindCourseIdAsync(
            pin.CourseVersionId,
            ct
        ) ?? throw Missing();
        await publications.AcquireAsync(courseId, PublicationLock.Shared, ct);
        if (!await CanReadPublishedAsync(pin.CourseVersionId, ct))
            throw Missing();
        var frozen = await db.Set<SessionActivity>()
            .AsNoTracking()
            .Where(row =>
                row.SessionId == sessionId
                && row.BlockId == blockId
                && row.Type == BlockType.Exercise
                && row.SchemaVersion == QuizExercise.Version
            )
            .Select(row => new
            {
                row.Payload,
                row.AnswerJson,
                row.SchemaVersion,
            })
            .SingleOrDefaultAsync(ct)
            ?? throw Missing();
        var result = await ReadQuizAudioAsync(
            frozen.Payload,
            frozen.AnswerJson,
            frozen.SchemaVersion,
            questionId,
            ct
        );
        await tx.CommitAsync(ct);
        return result;
    }

    private async Task<MediaBytes> ReadQuizAudioAsync(
        string payload,
        string? rubric,
        string schema,
        string questionId,
        CancellationToken ct
    )
    {
        if (
            schema != QuizExercise.Version
            || rubric is null
            || questionId.Length > 64
        )
            throw Missing();
        QuizQuestion? question;
        try
        {
            question = QuizExercise
                .Read(payload, rubric)
                .Prompt.Questions.SingleOrDefault(row => row.Id == questionId);
        }
        catch (Exception ex)
            when (ex is DomainException or System.Text.Json.JsonException)
        {
            throw Missing();
        }
        if (question?.AudioAssetId is not Guid id)
            throw Missing();
        var audio = await ReadyAsync(id, "audio", ct) ?? throw Missing();
        return new(audio.Bytes, audio.Asset.MimeType);
    }

    public async Task<VideoPlaybackDto> PlaybackAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    )
    {
        var result = await ReadSessionAsync(
            actor,
            sessionId,
            blockId,
            null,
            ct
        );
        return result.Playback;
    }

    public async Task<MediaBytes> SessionContentAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        string slot,
        CancellationToken ct
    )
    {
        var result = await ReadSessionAsync(
            actor,
            sessionId,
            blockId,
            slot,
            ct
        );
        return result.Bytes ?? throw Missing();
    }

    private async Task<(
        VideoPlaybackDto Playback,
        MediaBytes? Bytes
    )> ReadSessionAsync(
        Actor actor,
        Guid sessionId,
        Guid blockId,
        string? slot,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var current = await RequireCurrentLearnerAsync(actor, ct);
        var pin = await GetAsync(sessionId, current.Id, ct) ?? throw Missing();
        var course = await publications.FindCourseIdAsync(
            pin.CourseVersionId,
            ct
        ) ?? throw Missing();
        await publications.AcquireAsync(course, PublicationLock.Shared, ct);
        videoBytes = captionsBytes = null;
        var view = await new VideoPlaybackUseCase(this, this).GetAsync(
            current,
            sessionId,
            blockId,
            ct
        );
        var bytes = slot switch
        {
            null => null,
            "content" => videoBytes,
            "captions" => captionsBytes,
            _ => throw Missing(),
        };
        if (slot is not null && (view.State != "Ready" || bytes is null))
            throw Missing();
        await tx.CommitAsync(ct);
        return (view, bytes);
    }

    private async Task<Actor> RequireCurrentLearnerAsync(
        Actor caller,
        CancellationToken ct
    )
    {
        var principal = http.HttpContext?.User;
        var claims = identityOptions.Value.ClaimsIdentity;
        if (
            principal?.Identity?.IsAuthenticated != true
            || !Guid.TryParse(
                principal.FindFirstValue(claims.UserIdClaimType),
                out var id
            )
            || id != caller.Id
            || principal.FindFirstValue(claims.SecurityStampClaimType)
                is not { } stamp
            || !string.Equals(
                await db
                    .Users.AsNoTracking()
                    .Where(x => x.Id == id)
                    .Select(x => x.SecurityStamp)
                    .SingleOrDefaultAsync(ct),
                stamp,
                StringComparison.Ordinal
            )
        )
            throw new UseCaseException(
                401,
                "identity.invalid_session",
                "Sign in again."
            );
        var current = await identity.GetActorAsync(id, ct);
        if (current is null || current.AccountKind != "Learner")
            throw Missing();
        return current;
    }

    public Task<VideoSessionPin?> GetAsync(
        Guid sessionId,
        Guid actorId,
        CancellationToken ct
    ) => ReadPinAsync(sessionId, actorId, false, ct);

    private async Task<VideoSessionPin?> ReadPinAsync(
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

    public async Task<VideoReadSnapshot?> ReadAuthorizedAsync(
        Guid actorId,
        Guid sessionId,
        Guid enrollmentId,
        Guid courseVersionId,
        Guid lessonId,
        Guid blockId,
        CancellationToken ct
    )
    {
        var pin = await GetAsync(sessionId, actorId, ct);
        if (
            pin is null
            || pin.EnrollmentId != enrollmentId
            || pin.CourseVersionId != courseVersionId
            || pin.LessonId != lessonId
            || !await CanReadPublishedAsync(courseVersionId, ct)
        )
            return null;
        var frozen = await db.Set<SessionActivity>()
            .AsNoTracking()
            .Where(a =>
                a.SessionId == sessionId
                && a.BlockId == blockId
                && a.Type == BlockType.Instruction
            )
            .Select(a => a.Payload)
            .SingleOrDefaultAsync(ct);
        if (frozen is null || !ContentBlock.HasVideoPayload(frozen))
            return null;
        if (
            !await db.ContentBlocks.AnyAsync(
                b =>
                    b.Id == blockId
                    && b.LessonId == lessonId
                    && b.Type == BlockType.Instruction,
                ct
            )
            || !await db.Set<Lesson>()
                .AnyAsync(
                    l =>
                        l.Id == lessonId
                        && EF.Property<Guid>(l, "CourseVersionId")
                            == courseVersionId,
                    ct
                )
        )
            return null;
        var attachment = await db.Set<VideoAttachment>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.BlockId == blockId, ct);
        if (attachment is null)
            return new(
                courseVersionId,
                lessonId,
                blockId,
                null,
                null,
                null,
                null
            );
        var audio = ContentBlock.IsAudioPayload(frozen);
        var set = await ReadSetAsync(attachment, audio, ct);
        if (set is null)
            return new(
                courseVersionId,
                lessonId,
                blockId,
                null,
                null,
                null,
                null
            );
        videoBytes = new(set.Video.Bytes, set.Video.Asset.MimeType);
        captionsBytes = set.Captions is { } captions
            ? new(captions.Bytes, captions.Asset.MimeType)
            : null;
        var transcript = set.Transcript;
        return new(
            courseVersionId,
            lessonId,
            blockId,
            Resource(set.Video.Asset),
            set.Captions is { } track ? Resource(track.Asset) : null,
            transcript is null ? null : Resource(transcript.Asset),
            transcript is null
                ? null
                : Encoding.UTF8.GetString(transcript.Bytes),
            audio ? "audio" : "video",
            AllowMissingCompanions: true
        );
    }

    private async Task<bool> CanReadPublishedAsync(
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

    private async Task<ReadyMediaAsset?> ReadyAsync(
        Guid id,
        string mime,
        CancellationToken ct,
        Guid? ownerId = null
    )
    {
        var asset = await db.Set<MediaAsset>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (
            asset is null
            || (ownerId.HasValue && asset.OwnerId != ownerId)
            || asset.Status != MediaStatus.Ready
            || !DemoMediaPolicy.Matches(asset.MimeType, mime)
            || !policy.IsApproved(asset)
        )
            return null;
        var payload = await db.Set<PrivateMediaPayload>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.AssetId == id, ct);
        return payload?.ReadVerified(asset) is { } bytes
            ? new(asset, bytes)
            : null;
    }

    private async Task<ReadyMediaSet?> ReadSetAsync(
        VideoAttachment attachment,
        bool audio,
        CancellationToken ct
    )
    {
        var video = await ReadyAsync(
            attachment.VideoAssetId,
            audio ? "audio" : "video",
            ct
        );
        var captions = attachment.CaptionsAssetId is Guid captionId
            ? await ReadyAsync(captionId, "text/vtt", ct)
            : null;
        var transcript = attachment.TranscriptAssetId is Guid transcriptId
            ? await ReadyAsync(transcriptId, "text/plain", ct)
            : null;
        return
            video is null
            || attachment.CaptionsAssetId.HasValue && captions is null
            || attachment.TranscriptAssetId.HasValue && transcript is null
            ? null
            : new(video, captions, transcript);
    }

    private static MediaBytes Slot(ReadyMediaSet set, string slot)
    {
        var asset = (
            slot switch
            {
                "content" => set.Video,
                "captions" => set.Captions,
                "transcript" => set.Transcript,
                _ => null,
            }
        ) ?? throw Missing();
        return new(asset.Bytes, asset.Asset.MimeType);
    }

    private static VideoResource Resource(MediaAsset asset) =>
        new(
            asset.Id,
            asset.Status.ToString(),
            true,
            asset.RightsConfirmedAt,
            asset.LicenseCode,
            asset.LicenseEvidence,
            asset.Attribution,
            "en",
            null
        );

    private static MediaAssetView View(MediaAsset a) =>
        new(
            a.Id,
            a.MimeType,
            a.ByteLength,
            a.Status.ToString(),
            a.Revision,
            a.Attribution
        );

    private void Audit(
        Guid actor,
        string action,
        Guid target,
        Guid correlation,
        object details
    ) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor,
                    action,
                    "Media",
                    target,
                    clock.GetUtcNow(),
                    correlation,
                    details
                )
            );

    private static UseCaseException Missing() =>
        new(404, "media.not_found", "Media not available.");

    private static UseCaseException Stale() =>
        new(409, "media.stale_revision", "Refresh before retrying.");
}
