namespace EStudy.Application.Identity;

public sealed record TeacherRecoveryInput(
    Guid ExpectedAccountId,
    string? Email,
    string? Password
);
