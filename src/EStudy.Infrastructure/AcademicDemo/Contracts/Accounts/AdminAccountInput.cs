namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record AdminAccountInput(
    Guid ExpectedAccountId,
    string? Kind,
    string? Name,
    string? Email,
    string? Password,
    string? ConfirmPassword,
    Guid? LinkedLearnerId
);
