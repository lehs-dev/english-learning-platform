using EStudy.Application.SelfStudy.Catalog;

namespace EStudy.Application.SelfStudy.Catalog;

public sealed record StudyPlanItem(
    string Type,
    string Title,
    string Id,
    int Minutes,
    string? ActivityCompletionKey = null,
    int? RemainingMinutes = null
)
{
    public string CompletionKey =>
        ActivityCompletionKey ?? StudyCatalogPolicy.StudyKey(Id);
}
