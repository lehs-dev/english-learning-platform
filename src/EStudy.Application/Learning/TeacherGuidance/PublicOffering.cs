namespace EStudy.Application.Learning;

public sealed record PublicOffering(
    Guid Id,
    Guid ProfileId,
    string Title,
    string Level,
    Guid CourseVersionId,
    Guid Revision,
    bool HasSeat
);
