namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record PlanItem(
    string Type,
    string Title,
    string Id,
    int Minutes,
    string? ActivityCompletionKey = null,
    int? RemainingMinutes = null
)
{
    public string CompletionKey =>
        ActivityCompletionKey ?? AcademicCatalog.StudyKey(Id);
}
