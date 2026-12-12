namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record SessionInput(
    string Action,
    string? ItemId,
    string? Value,
    bool Skip,
    int? Index,
    Guid? ExpectedRevision = null,
    Guid? RequestKey = null
);
