using EStudy.Domain.Common;

namespace EStudy.Domain.Media;

// P-14: immutable byte identity and rights facts. A new object/license
// requires a new asset, never an overwrite of a referenced asset.
public sealed class MediaAsset
{
    private MediaAsset() { }

    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string ObjectKey { get; private set; } = null!;
    public string ContentHash { get; private set; } = null!;
    public string MimeType { get; private set; } = null!;
    public long ByteLength { get; private set; }
    public string LicenseCode { get; private set; } = null!;
    public string LicenseEvidence { get; private set; } = null!;
    public string Attribution { get; private set; } = null!;
    public DateTimeOffset RightsConfirmedAt { get; private set; }
    public MediaStatus Status { get; private set; }
    public Guid Revision { get; private set; }

    // Called only after the application has verified bytes, approved policy
    // and a durable private object. This factory does not approve a license.
    public static MediaAsset RegisterPendingScan(
        Guid id,
        Guid ownerId,
        string objectKey,
        string contentHash,
        string mimeType,
        long byteLength,
        string licenseCode,
        string licenseEvidence,
        string attribution,
        DateTimeOffset rightsConfirmedAt,
        Guid revision
    )
    {
        if (
            id == Guid.Empty
            || ownerId == Guid.Empty
            || revision == Guid.Empty
            || byteLength <= 0
            || contentHash is null
            || contentHash.Length != 64
            || !contentHash.All(Uri.IsHexDigit)
        )
            throw new DomainException(
                "media.invalid_metadata",
                "Invalid verified media metadata."
            );
        return new MediaAsset
        {
            Id = id,
            OwnerId = ownerId,
            ObjectKey = Required(objectKey, 450, "media.invalid_metadata"),
            ContentHash = contentHash.ToLowerInvariant(),
            MimeType = Required(mimeType, 128, "media.invalid_metadata"),
            ByteLength = byteLength,
            LicenseCode = Required(licenseCode, 128, "media.license_required"),
            LicenseEvidence = Required(
                licenseEvidence,
                1000,
                "media.license_required"
            ),
            Attribution = Required(attribution, 1000, "media.license_required"),
            RightsConfirmedAt = rightsConfirmedAt,
            Status = MediaStatus.PendingScan,
            Revision = revision,
        };
    }

    // The caller must be a trusted scanner adapter, not an author request.
    public void RecordCleanScan(string scannedHash, Guid revision)
    {
        if (
            !string.Equals(
                ContentHash,
                scannedHash,
                StringComparison.OrdinalIgnoreCase
            )
        )
            throw new DomainException(
                "media.scan_mismatch",
                "Scan does not identify the registered bytes."
            );
        if (Status == MediaStatus.Ready)
            return; // replay of the same clean result
        if (Status != MediaStatus.PendingScan)
            throw new DomainException(
                "media.invalid_transition",
                "Quarantined media cannot become ready."
            );
        ChangeStatus(MediaStatus.Ready, revision);
    }

    public void Quarantine(Guid revision)
    {
        if (Status == MediaStatus.Quarantined)
            return;
        ChangeStatus(MediaStatus.Quarantined, revision);
    }

    public void RequireReady()
    {
        if (Status != MediaStatus.Ready)
            throw new DomainException("media.not_ready", "Media is not ready.");
    }

    private void ChangeStatus(MediaStatus status, Guid revision)
    {
        if (revision == Guid.Empty || revision == Revision)
            throw new DomainException(
                "media.invalid_revision",
                "A new revision is required."
            );
        Status = status;
        Revision = revision;
    }

    private static string Required(string? value, int max, string code)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new DomainException(
                code,
                "Required media metadata is missing or too long."
            );
        return value.Trim();
    }
}
