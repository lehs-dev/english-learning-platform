namespace EStudy.Application.Identity;

public sealed record TeacherReissueInput(
    Guid ExpectedAccountId,
    Guid ExpectedRevision,
    Guid RequestId,
    string? Reason
);
