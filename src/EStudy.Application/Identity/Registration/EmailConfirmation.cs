namespace EStudy.Application.Identity;

public sealed record EmailConfirmation(Guid UserId, string Email, string Token);
