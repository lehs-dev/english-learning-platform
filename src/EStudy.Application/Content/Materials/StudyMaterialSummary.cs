namespace EStudy.Application.Content.Materials;

public sealed record StudyMaterialSummary(
    string Id,
    string Module,
    string Title,
    string? Level,
    string Status,
    bool HasDraft,
    Guid? Revision,
    DateTimeOffset? UpdatedAt
);
