namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record UnlockInput(
    Guid ExpectedAccountId,
    Guid Revision,
    string? Reason
);
