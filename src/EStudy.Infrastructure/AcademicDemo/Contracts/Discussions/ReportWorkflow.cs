namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record ReportWorkflow(
    Guid Revision,
    string? Action,
    Guid? ModeratorId,
    string? Reason
);
