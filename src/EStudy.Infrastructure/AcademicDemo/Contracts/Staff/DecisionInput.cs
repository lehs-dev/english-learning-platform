namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record DecisionInput(
    Guid Revision,
    bool Approve,
    string? Reason,
    Guid? RequestId
);
