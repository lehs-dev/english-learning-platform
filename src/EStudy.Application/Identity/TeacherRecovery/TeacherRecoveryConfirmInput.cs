namespace EStudy.Application.Identity;

public sealed record TeacherRecoveryConfirmInput(
    Guid ExpectedAccountId,
    string? Email,
    string? Token
);
