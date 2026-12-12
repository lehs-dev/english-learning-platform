namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record SuspensionInput(
    Guid Revision,
    bool Suspend,
    string Reason
);
