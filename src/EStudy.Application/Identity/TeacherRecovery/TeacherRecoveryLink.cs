namespace EStudy.Application.Identity;

public sealed record TeacherRecoveryLink(
    Guid UserId,
    string Email,
    string Token
);
