namespace EStudy.Application.Learning;

// Read projection of the UC-21 asset, not a second aggregate or an ingest policy.
// The adapter obtains these facts from the current authorized attachment.
public sealed record VideoResource(
    Guid AssetId,
    string Status,
    bool RightsApproved,
    DateTimeOffset? RightsConfirmedAt,
    string? LicenseCode,
    string? LicenseEvidence,
    string? Attribution,
    string? LanguageCode,
    string? Accent
);
