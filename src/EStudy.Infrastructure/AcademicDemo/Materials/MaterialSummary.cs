namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record MaterialSummary(
    string Id,
    string Module,
    string Title,
    string? Level,
    string Status,
    bool HasDraft,
    Guid? Revision,
    DateTimeOffset? UpdatedAt
);
