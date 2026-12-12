namespace EStudy.Application.Identity;

public sealed record TeacherActivationInput(
    Guid ExpectedAccountId,
    Guid GrantId,
    Guid RequestId,
    string? LearnerPassword,
    string? NewPassword,
    string? ConfirmPassword
);
