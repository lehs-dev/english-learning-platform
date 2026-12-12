namespace EStudy.Application.Identity;

public sealed record TeacherProfileCommand(
    Guid ExpectedAccountId,
    Guid ExpectedRevision
);
