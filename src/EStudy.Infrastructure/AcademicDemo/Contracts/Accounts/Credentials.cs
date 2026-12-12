namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record Credentials(
    string? Email,
    string? Password,
    string? Portal,
    bool RememberMe = false
);
