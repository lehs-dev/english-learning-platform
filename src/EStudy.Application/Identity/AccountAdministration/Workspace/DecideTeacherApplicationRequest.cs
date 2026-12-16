namespace EStudy.Application.Identity.Administration;

public sealed record DecideTeacherApplicationRequest(
    Guid Revision,
    bool Approve,
    string? Reason,
    Guid? RequestId
);
