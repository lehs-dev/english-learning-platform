namespace EStudy.Application.Identity;

public sealed record LearnerRegistration(
    string Email,
    string Password,
    string? DisplayName
);
