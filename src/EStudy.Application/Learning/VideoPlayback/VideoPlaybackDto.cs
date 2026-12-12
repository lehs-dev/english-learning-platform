namespace EStudy.Application.Learning;

public sealed record VideoPlaybackDto(
    string State,
    Guid SessionId,
    Guid BlockId,
    string? LanguageCode = null,
    string? Accent = null,
    string? LicenseCode = null,
    string? Attribution = null,
    string? CaptionAttribution = null,
    string? TranscriptAttribution = null,
    string? Transcript = null,
    string? VideoUrl = null,
    string? CaptionsUrl = null,
    string Kind = "video",
    bool AllowMissingCompanions = false
);
