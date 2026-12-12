namespace EStudy.Application.Identity;

public sealed record PasswordResetLink(Guid UserId, string Email, string Token);
