namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record Registration(
    string? Name,
    string? Email,
    string? Password,
    string? ConfirmPassword
);
