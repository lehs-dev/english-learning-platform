namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record AvatarChange(
    Guid ExpectedAccountId,
    Guid? ExpectedRevision
);
