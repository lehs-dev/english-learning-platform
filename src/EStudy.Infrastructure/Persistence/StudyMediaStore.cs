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

internal sealed class StudyMediaStore(StudyDbContext db, DemoMediaPolicy policy, IIdentityAccess identity,
    IPrivilegedContentTransaction security, CourseStore courses, CoursePublicationStore publications,
    GovernanceAuthority authority, IGovernedAdminRead adminRead, IHttpContextAccessor http, IOptions<IdentityOptions> identityOptions, TimeProvider clock)
    : IStudyMedia, IVideoSessionQueries, IVideoPlaybackSource
{
    private MediaBytes? videoBytes;
    private MediaBytes? captionsBytes;

    public Task<bool> EnabledAsync(Actor actor, CancellationToken ct) =>
        Task.FromResult(policy.Enabled && actor.AccountKind == "Teacher" && actor.Has(Permissions.Create) && !actor.Has(Permissions.AdminAccess));

    private static void RequireTeacher(Actor actor, Guid expected)
    {
        if (expected != actor.Id || actor.AccountKind != "Teacher" || !actor.Has(Permissions.Create) || actor.Has(Permissions.AdminAccess))
            throw GovernanceAuthority.Denied();
    }

    public async Task<MediaAssetView> UploadAsync(Actor actor, Guid expectedAccountId, Guid requestId, string? mime, Stream body, CancellationToken ct)
    {
        policy.RequireEnabled();
        RequireTeacher(actor, expectedAccountId);
        if (requestId == Guid.Empty) throw new UseCaseException(400, "media.invalid_request", "Request ID is required.");
        using var staged = new MemoryStream();
        var buffer = new byte[65536];
        var limit = DemoMediaPolicy.IsWebm(mime) ? PrivateMediaPayload.MaxBytes : 65536;
        while (true)
        {
            var read = await body.ReadAsync(buffer.AsMemory(), ct);
            if (read == 0) break;
            if (read > limit - staged.Length) throw new UseCaseException(413, "media.too_large", "Media exceeds Development limit.");
            staged.Write(buffer, 0, read);
        }
        if (staged.Length == 0) throw new UseCaseException(400, "media.empty", "Media is empty.");
        var verified = await policy.VerifyAsync(staged.ToArray(), mime, ct);
        return await security.ExecuteAsync(actor, Permissions.Create, async current =>
        {
            RequireTeacher(current, expectedAccountId);
            var key = current.Id.ToString("N") + "/" + requestId.ToString("N");
            var existing = await db.Set<MediaAsset>().SingleOrDefaultAsync(x => x.ObjectKey == key, ct);
            if (existing is not null)
            {
                if (existing.OwnerId != current.Id || existing.ContentHash != verified.Verified.ContentHash ||
                    existing.MimeType != verified.Verified.MimeType || existing.ByteLength != verified.Verified.ByteLength ||
                    !policy.IsApproved(existing))
                    throw new UseCaseException(409, "media.request_conflict", "Request ID already binds other bytes or rights.");
                return View(existing);
            }
            var asset = MediaAsset.RegisterPendingScan(Guid.NewGuid(), current.Id, key, verified.Verified.ContentHash,
                verified.Verified.MimeType, verified.Verified.ByteLength, DemoMediaPolicy.License, verified.Rights.Evidence,
                verified.Rights.Attribution, clock.GetUtcNow(), Guid.NewGuid());
            if (!policy.IsApproved(asset)) throw GovernanceAuthority.Denied();
            var payload = await PrivateMediaPayload.CaptureAsync(asset, verified.Verified, staged, ct);
            db.Set<MediaAsset>().Add(asset);
            db.Set<PrivateMediaPayload>().Add(payload);
            Audit(current.Id, "media.upload", asset.Id, requestId, new { asset.MimeType, asset.ByteLength });
            await db.SaveChangesAsync(ct);
            return View(asset);
        }, ct);
    }

    public Task<MediaAssetView> ScanAsync(Actor actor, Guid id, MediaRevisionInput input, CancellationToken ct) =>
        security.ExecuteAsync(actor, Permissions.Create, async current =>
        {
            policy.RequireEnabled();
            RequireTeacher(current, input.ExpectedAccountId);
            var asset = await db.Set<MediaAsset>().SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == current.Id, ct) ?? throw Missing();
            if (asset.Revision != input.Revision) throw Stale();
            if (asset.Status != MediaStatus.PendingScan) return View(asset);
            var payload = await db.Set<PrivateMediaPayload>().AsNoTracking().SingleOrDefaultAsync(x => x.AssetId == id, ct);
            var bytes = payload?.ReadForScan(asset);
            var clean = false;
            if (bytes is not null && policy.IsApproved(asset))
            {
                try
                {
                    var verified = await policy.VerifyAsync(bytes, asset.MimeType, ct);
                    clean = verified.Verified.ContentHash == asset.ContentHash && policy.IsApproved(asset);
                }
                catch (UseCaseException ex) when (ex.Status is 400 or 403 or 413 or 415) { }
            }
            if (clean) asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid());
            else asset.Quarantine(Guid.NewGuid());
            Audit(current.Id, "media.scan", asset.Id, asset.Revision, new { status = asset.Status.ToString() });
            await db.SaveChangesAsync(ct);
            return View(asset);
        }, ct);

    public Task<CourseDto> AttachAsync(Actor actor, Guid versionId, Guid blockId, VideoAttachInput input, CancellationToken ct) =>
        security.ExecuteAsync(actor, Permissions.Create, async current =>
        {
            policy.RequireEnabled();
            RequireTeacher(current, input.ExpectedAccountId);
            var course = await courses.FindAsync(versionId, ct);
            if (course is null || !await courses.CanAuthorAsync(course, current, ct)) throw Missing();
            await publications.AcquireAsync(course.CourseId, PublicationLock.Exclusive, ct);
            if (course.Revision != input.Revision) throw Stale();
            var format = input.Kind switch
            {
                null or "video" => "video/webm", "audio" => "audio/webm",
                _ => throw new UseCaseException(400, "media.invalid_type", "Chọn video hoặc âm thanh WebM.")
            };
            foreach (var (id, mime) in new[] { (input.VideoAssetId, format), (input.CaptionsAssetId, "text/vtt"), (input.TranscriptAssetId, "text/plain") })
            {
                var asset = await db.Set<MediaAsset>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
                MediaAccess.RequireOwnerRead(current, asset);
                if (asset!.MimeType != mime || await ReadyAsync(id, mime, ct) is null)
                    throw new UseCaseException(409, "media.not_ready", "All three approved media resources must be available.");
            }
            try
            {
                course.AttachVideo(blockId, input.VideoAssetId, input.CaptionsAssetId, input.TranscriptAssetId,
                    Guid.NewGuid(), format == "audio/webm", input.Replace);
                course.RecordContribution(current.Id);
            }
            catch (DomainException ex) { throw new UseCaseException(ex.Code == "content.not_found" ? 404 : 409, ex.Code, ex.Message); }
            Audit(current.Id, input.Replace ? "media.replace" : "media.attach", versionId, course.Revision,
                new { blockId, format, input.VideoAssetId, input.CaptionsAssetId, input.TranscriptAssetId });
            await db.SaveChangesAsync(ct);
            return CourseUseCases.ToDto(course);
        }, ct);

    public Task<CourseDto> DetachAsync(Actor actor, Guid versionId, Guid blockId, MediaRevisionInput input, CancellationToken ct) =>
        security.ExecuteAsync(actor, Permissions.Create, async current =>
        {
            RequireTeacher(current, input.ExpectedAccountId);
            var course = await courses.FindAsync(versionId, ct);
            if (course is null || !await courses.CanAuthorAsync(course, current, ct)) throw Missing();
            await publications.AcquireAsync(course.CourseId, PublicationLock.Exclusive, ct);
            if (course.Revision != input.Revision) throw Stale();
            try
            {
                db.Remove(course.DetachMedia(blockId, Guid.NewGuid()));
                course.RecordContribution(current.Id);
            }
            catch (DomainException ex) { throw new UseCaseException(ex.Code == "content.not_found" ? 404 : 409, ex.Code, ex.Message); }
            Audit(current.Id, "media.detach", versionId, course.Revision, new { blockId });
            await db.SaveChangesAsync(ct);
            return CourseUseCases.ToDto(course);
        }, ct);

    public async Task<MediaAssetView> QuarantineAsync(Guid id, MediaQuarantineInput input, CancellationToken ct)
    {
        policy.RequireEnabled();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var actor = await authority.RequireAsync(Permissions.Unpublish, true, true, ct);
        if (actor.UserId != input.ExpectedAccountId || !actor.Scopes.Contains(UserManagementScope.AllTeachers) ||
            !actor.Scopes.Contains(UserManagementScope.AllLearners)) throw GovernanceAuthority.Denied();
        var reason = input.Reason?.Trim();
        if (reason is null || reason.Length is < 1 or > 500) throw new UseCaseException(400, "media.reason_required", "Reason required.");
        var asset = await db.Set<MediaAsset>().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        if (asset.Revision != input.Revision) throw Stale();
        if (asset.Status != MediaStatus.Quarantined)
        {
            asset.Quarantine(Guid.NewGuid());
            Audit(actor.UserId, "media.quarantine", asset.Id, asset.Revision, new { reason });
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return View(asset);
    }

    public Task<MediaBytes> OwnerContentAsync(Actor actor, Guid id, CancellationToken ct) =>
        security.ExecuteAsync(actor, Permissions.Create, async current =>
        {
            policy.RequireEnabled();
            RequireTeacher(current, actor.Id);
            var asset = await db.Set<MediaAsset>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            MediaAccess.RequireOwnerRead(current, asset);
            var ready = await ReadyAsync(id, asset!.MimeType, ct) ?? throw Missing();
            return new MediaBytes(ready.Bytes, ready.Asset.MimeType);
        }, ct);

    public Task<MediaBytes> ReviewerContentAsync(Actor actor, Guid versionId, Guid blockId, string slot, CancellationToken ct) =>
        adminRead.ExecuteAsync(Permissions.Review, false, async () =>
        {
            policy.RequireEnabled();
            var current = await identity.GetActorAsync(actor.Id, ct);
            if (current?.AccountKind != "Admin" || !current.Has(Permissions.AdminAccess) || !current.Has(Permissions.Review))
                throw GovernanceAuthority.Denied();
            var course = await courses.FindAsync(versionId, ct);
            if (course is null || course.Status is not (PublicationStatus.InReview or PublicationStatus.Approved) ||
                !course.IsIndependent(current.Id)) throw Missing();
            if (await courses.FindLinkedAccountAsync(current.Id, ct) is { } linked && !course.IsIndependent(linked)) throw Missing();
            await publications.AcquireAsync(course.CourseId, PublicationLock.Shared, ct);
            if (await db.Set<CourseVersionAccessBlock>().AnyAsync(x => x.CourseVersionId == versionId, ct)) throw Missing();
            var block = course.Lessons.SelectMany(l => l.Blocks).SingleOrDefault(b => b.Id == blockId);
            if (block?.Video is not { } attachment) throw Missing();
            var set = await ReadSetAsync(attachment, block.IsAudio, ct) ?? throw Missing();
            return Slot(set, slot);
        }, ct);

    public async Task<VideoPlaybackDto> PlaybackAsync(Actor actor, Guid sessionId, Guid blockId, CancellationToken ct)
    {
        var result = await ReadSessionAsync(actor, sessionId, blockId, null, ct);
        return result.Playback;
    }
    public async Task<MediaBytes> SessionContentAsync(Actor actor, Guid sessionId, Guid blockId, string slot, CancellationToken ct)
    {
        var result = await ReadSessionAsync(actor, sessionId, blockId, slot, ct);
        return result.Bytes ?? throw Missing();
    }

    private async Task<(VideoPlaybackDto Playback, MediaBytes? Bytes)> ReadSessionAsync(Actor actor, Guid sessionId, Guid blockId, string? slot, CancellationToken ct)
    {
        policy.RequireEnabled();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var current = await RequireCurrentLearnerAsync(actor, ct);
        var pin = await GetAsync(sessionId, current.Id, ct) ?? throw Missing();
        var course = await publications.FindCourseIdAsync(pin.CourseVersionId, ct) ?? throw Missing();
        await publications.AcquireAsync(course, PublicationLock.Shared, ct);
        videoBytes = captionsBytes = null;
        var view = await new VideoPlaybackUseCase(this, this).GetAsync(current, sessionId, blockId, ct);
        var bytes = slot switch { null => null, "content" => videoBytes, "captions" => captionsBytes, _ => throw Missing() };
        if (slot is not null && (view.State != "Ready" || bytes is null)) throw Missing();
        await tx.CommitAsync(ct);
        return (view, bytes);
    }

    private async Task<Actor> RequireCurrentLearnerAsync(Actor caller, CancellationToken ct)
    {
        var principal = http.HttpContext?.User;
        var claims = identityOptions.Value.ClaimsIdentity;
        if (principal?.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(principal.FindFirstValue(claims.UserIdClaimType), out var id) || id != caller.Id ||
            principal.FindFirstValue(claims.SecurityStampClaimType) is not { } stamp ||
            !string.Equals(await db.Users.AsNoTracking().Where(x => x.Id == id).Select(x => x.SecurityStamp).SingleOrDefaultAsync(ct), stamp, StringComparison.Ordinal))
            throw new UseCaseException(401, "identity.invalid_session", "Sign in again.");
        var current = await identity.GetActorAsync(id, ct);
        if (current is null || current.AccountKind != "Learner") throw Missing();
        return current;
    }

    public async Task<VideoSessionPin?> GetAsync(Guid sessionId, Guid actorId, CancellationToken ct)
    {
        var row = await (from s in db.Sessions.AsNoTracking()
                         join e in db.Enrollments.AsNoTracking() on s.EnrollmentId equals e.Id
                         where s.Id == sessionId && e.UserId == actorId && e.CourseVersionId == s.CourseVersionId &&
                               e.Status != EnrollmentStatus.Withdrawn && (s.Status == SessionStatus.Active || s.Status == SessionStatus.Paused)
                         select new { s.Id, s.EnrollmentId, s.CourseVersionId, s.LessonId, s.Status }).SingleOrDefaultAsync(ct);
        return row is null ? null : new(row.Id, row.EnrollmentId, row.CourseVersionId, row.LessonId, row.Status.ToString());
    }

    public async Task<VideoReadSnapshot?> ReadAuthorizedAsync(Guid actorId, Guid sessionId, Guid enrollmentId, Guid courseVersionId, Guid lessonId, Guid blockId, CancellationToken ct)
    {
        var pin = await GetAsync(sessionId, actorId, ct);
        if (pin is null || pin.EnrollmentId != enrollmentId || pin.CourseVersionId != courseVersionId || pin.LessonId != lessonId ||
            !await db.CourseVersions.AnyAsync(v => v.Id == courseVersionId && v.Status == PublicationStatus.Published, ct) ||
            !await db.Set<PublicationWindow>().AnyAsync(p => p.CourseVersionId == courseVersionId, ct) ||
            await db.Set<CourseVersionAccessBlock>().AnyAsync(b => b.CourseVersionId == courseVersionId, ct)) return null;
        var frozen = await db.Set<SessionActivity>().AsNoTracking().Where(a => a.SessionId == sessionId && a.BlockId == blockId && a.Type == BlockType.Instruction)
            .Select(a => a.Payload).SingleOrDefaultAsync(ct);
        if (frozen is null || !ContentBlock.HasVideoPayload(frozen)) return null;
        if (!await db.ContentBlocks.AnyAsync(b => b.Id == blockId && b.LessonId == lessonId && b.Type == BlockType.Instruction, ct) ||
            !await db.Set<Lesson>().AnyAsync(l => l.Id == lessonId && EF.Property<Guid>(l, "CourseVersionId") == courseVersionId, ct)) return null;
        var attachment = await db.Set<VideoAttachment>().AsNoTracking().SingleOrDefaultAsync(x => x.BlockId == blockId, ct);
        if (attachment is null) return new(courseVersionId, lessonId, blockId, null, null, null, null);
        var audio = ContentBlock.IsAudioPayload(frozen);
        var set = await ReadSetAsync(attachment, audio, ct);
        if (set is null) return new(courseVersionId, lessonId, blockId, null, null, null, null);
        videoBytes = new(set.Video.Bytes, set.Video.Asset.MimeType);
        captionsBytes = new(set.Captions.Bytes, set.Captions.Asset.MimeType);
        return new(courseVersionId, lessonId, blockId, Resource(set.Video.Asset), Resource(set.Captions.Asset),
            Resource(set.Transcript.Asset), Encoding.UTF8.GetString(set.Transcript.Bytes), audio ? "audio" : "video");
    }

    private sealed record ReadyAsset(MediaAsset Asset, byte[] Bytes);
    private sealed record ReadySet(ReadyAsset Video, ReadyAsset Captions, ReadyAsset Transcript);
    private async Task<ReadyAsset?> ReadyAsync(Guid id, string mime, CancellationToken ct)
    {
        var asset = await db.Set<MediaAsset>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (asset is null || asset.Status != MediaStatus.Ready || asset.MimeType != mime || !policy.IsApproved(asset)) return null;
        var payload = await db.Set<PrivateMediaPayload>().AsNoTracking().SingleOrDefaultAsync(x => x.AssetId == id, ct);
        return payload?.ReadVerified(asset) is { } bytes ? new(asset, bytes) : null;
    }
    private async Task<ReadySet?> ReadSetAsync(VideoAttachment attachment, bool audio, CancellationToken ct)
    {
        var video = await ReadyAsync(attachment.VideoAssetId, audio ? "audio/webm" : "video/webm", ct);
        var captions = await ReadyAsync(attachment.CaptionsAssetId, "text/vtt", ct);
        var transcript = await ReadyAsync(attachment.TranscriptAssetId, "text/plain", ct);
        return video is null || captions is null || transcript is null ? null : new(video, captions, transcript);
    }
    private static MediaBytes Slot(ReadySet set, string slot)
    {
        var asset = slot switch { "content" => set.Video, "captions" => set.Captions, "transcript" => set.Transcript, _ => throw Missing() };
        return new(asset.Bytes, asset.Asset.MimeType);
    }
    private static VideoResource Resource(MediaAsset asset) =>
        new(asset.Id, asset.Status.ToString(), true, asset.RightsConfirmedAt, asset.LicenseCode, asset.LicenseEvidence, asset.Attribution, "en", null);
    private static MediaAssetView View(MediaAsset a) => new(a.Id, a.MimeType, a.ByteLength, a.Status.ToString(), a.Revision, a.Attribution);
    private void Audit(Guid actor, string action, Guid target, Guid correlation, object details) =>
        db.Set<GovernanceAuditLog>().Add(new(actor, action, "Media", target, clock.GetUtcNow(), correlation, details));
    private static UseCaseException Missing() => new(404, "media.not_found", "Media not available.");
    private static UseCaseException Stale() => new(409, "media.stale_revision", "Refresh before retrying.");
}
