namespace EStudy.Application.Learning;

public sealed record OfferingView(
    Guid Id,
    Guid CourseId,
    string Title,
    string Level,
    Guid Revision,
    bool Open,
    int? Capacity,
    int ActiveRelationships,
    Guid? ActiveVersionId
);
