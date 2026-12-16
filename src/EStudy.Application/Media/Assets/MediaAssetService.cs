using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Media;
using static EStudy.Application.Media.StudyMediaErrors;

namespace EStudy.Application.Media;

public sealed class MediaAssetService(
    IMediaAssetStore assets,
    StudyMediaPolicy policy,
    IMediaUploadStager staging,
    IPrivilegedContentTransaction security,
    IStudyMediaUnitOfWork unitOfWork,
    AccountGovernanceAuthority authority,
    StudyMediaReadAccess access,
    TimeProvider clock
)
{
    public Task<bool> EnabledAsync(Actor actor, CancellationToken ct) =>
        Task.FromResult(
            policy.Enabled
                && actor.AccountKind == "Teacher"
                && actor.Has(Permissions.Create)
                && !actor.Has(Permissions.AdminAccess)
        );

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
        StudyMediaActorPolicy.RequireTeacher(actor, expectedAccountId);
        if (requestId == Guid.Empty)
            throw new UseCaseException(
                400,
                "media.invalid_request",
                "Request ID is required."
            );
        using var staged = await staging.StageAsync(body, mime, ct);
        var verified = staged.Verified;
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
                StudyMediaActorPolicy.RequireTeacher(
                    current,
                    expectedAccountId
                );
                var key =
                    current.Id.ToString("N") + "/" + requestId.ToString("N");
                var existing = await assets.FindByObjectKeyAsync(key, ct);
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
                    return StudyMediaReadAccess.View(existing);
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
                    throw AccountGovernanceAuthority.Denied();
                await assets.AddAsync(asset, verified, staged.Bytes, ct);
                Audit(
                    current.Id,
                    "media.upload",
                    asset.Id,
                    requestId,
                    new { asset.MimeType, asset.ByteLength }
                );
                await unitOfWork.SaveAsync(ct);
                return StudyMediaReadAccess.View(asset);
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
        StudyMediaActorPolicy.RequireTeacher(actor, input.ExpectedAccountId);
        var pending = await assets.ReadAsync(id, ct, actor.Id)
            ?? throw Missing();
        if (pending.Revision != input.Revision)
            throw Stale();
        var clean = false;
        if (
            pending.Status == MediaStatus.PendingScan
            && policy.IsApproved(pending)
        )
        {
            if (await assets.ReadForScanAsync(pending, ct) is { } bytes)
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
                StudyMediaActorPolicy.RequireTeacher(
                    current,
                    input.ExpectedAccountId
                );
                var asset = await assets.FindAsync(id, ct, current.Id)
                    ?? throw Missing();
                if (asset.Revision != input.Revision)
                    throw Stale();
                if (asset.Status != MediaStatus.PendingScan)
                    return StudyMediaReadAccess.View(asset);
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
                await unitOfWork.SaveAsync(ct);
                return StudyMediaReadAccess.View(asset);
            },
            ct
        );
    }

    public async Task<MediaAssetView> QuarantineAsync(
        Guid id,
        MediaQuarantineInput input,
        CancellationToken ct
    )
    {
        policy.RequireEnabled();
        await using var tx = await unitOfWork.BeginAsync(ct);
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
            throw AccountGovernanceAuthority.Denied();
        var reason = input.Reason?.Trim();
        if (reason is null || reason.Length is < 1 or > 500)
            throw new UseCaseException(
                400,
                "media.reason_required",
                "Reason required."
            );
        var asset = await assets.FindAsync(id, ct) ?? throw Missing();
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
            await unitOfWork.SaveAsync(ct);
        }
        await tx.CommitAsync(ct);
        return StudyMediaReadAccess.View(asset);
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
                StudyMediaActorPolicy.RequireTeacher(current, actor.Id);
                var asset = await assets.ReadAsync(id, ct);
                MediaAccess.RequireOwnerRead(current, asset);
                var ready = await access.ReadyAsync(id, asset!.MimeType, ct)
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
        if (await access.ReadyAsync(id, "audio", ct, ownerId) is null)
            throw new UseCaseException(
                409,
                "media.question_audio_unavailable",
                "Chọn tệp âm thanh Ready do bạn tải lên."
            );
    }

    private void Audit(
        Guid actor,
        string action,
        Guid target,
        Guid correlation,
        object details
    ) =>
        unitOfWork.AddAudit(
            actor,
            action,
            target,
            clock.GetUtcNow(),
            correlation,
            details
        );
}
