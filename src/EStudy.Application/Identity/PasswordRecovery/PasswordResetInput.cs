namespace EStudy.Application.Identity;

public sealed record PasswordResetInput(
    Guid UserId,
    string? Token,
    string? NewPassword,
    string? ConfirmPassword
);
