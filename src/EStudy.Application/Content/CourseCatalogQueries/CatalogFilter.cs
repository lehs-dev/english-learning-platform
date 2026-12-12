using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed record CatalogFilter(
    ProficiencyLevel? Level,
    string? Search,
    int Page,
    string? TopicSlug = null,
    Guid? TeacherId = null,
    bool? Paid = null,
    string? SkillSlug = null,
    Guid? ExcludeEnrolledBy = null
);
