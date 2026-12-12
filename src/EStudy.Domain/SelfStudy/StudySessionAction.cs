namespace EStudy.Domain.SelfStudy;

public sealed record StudySessionAction(
    string Action,
    string? ItemId,
    string? Value,
    bool Skip,
    int? Index,
    Guid? ExpectedRevision = null,
    Guid? RequestKey = null
);
