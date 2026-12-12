namespace EStudy.Application.Learning;

public sealed record OfferingInput(
    Guid ExpectedAccountId,
    Guid CourseId,
    Guid? ExpectedRevision,
    bool Open,
    int? Capacity
);
