using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class Asset
{
    private Asset() { }

    public long Id { get; private set; }
    public Guid UploadedBy { get; private set; }
    public string Kind { get; private set; } = null!;
    public string Location { get; private set; } = null!;
    public string? SourceName { get; private set; }
    public string? LicenseNote { get; private set; }
    public int? DurationMs { get; private set; }
    public string State { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    public static Asset Register(
        Guid uploader,
        string kind,
        string location,
        string? source,
        string? license,
        int? durationMs,
        DateTime utc
    )
    {
        CatalogRules.RequireAuthor(uploader, utc);
        if (kind is not ("Video" or "Audio" or "Image") || durationMs <= 0)
            throw new DomainException(
                "catalog.invalid_asset",
                "Unsupported asset type or duration."
            );
        return new Asset
        {
            UploadedBy = uploader,
            Kind = kind,
            Location = CatalogRules.Required(location, 1200, "Location"),
            SourceName = CatalogRules.Optional(source, 240, "Source"),
            LicenseNote = CatalogRules.Optional(license, 500, "License"),
            DurationMs = durationMs,
            State = "Pending",
            CreatedAt = utc,
        };
    }

    public void Approve()
    {
        if (State != "Pending")
            throw new DomainException(
                "catalog.asset_not_pending",
                "Only pending media can be approved."
            );
        State = "Ready";
    }

    public void Block() => State = "Blocked";

    public void RequireUsable(LessonBlock block, bool requireDuration = true)
    {
        if (
            block.AssetId != Id
            || State != "Ready"
            || (
                block.Kind is "Video" or "Audio"
                && (
                    Kind != block.Kind
                    || (
                        requireDuration
                        && block.EndMs is null
                        && DurationMs is null
                    )
                )
            )
            || block.EndMs > DurationMs
        )
            throw new DomainException(
                "catalog.asset_unavailable",
                "The referenced media or clip is unavailable."
            );
    }
}
