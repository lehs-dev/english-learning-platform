namespace EStudy.Application.Media;

public sealed record MediaFixtureApproval(
    string? RightsKind,
    string? MimeType,
    string? LanguageCode,
    string? Evidence,
    string? Attribution
);
