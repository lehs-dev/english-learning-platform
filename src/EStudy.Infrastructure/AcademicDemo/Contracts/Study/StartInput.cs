namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record StartInput(
    string ActivityId,
    string Mode,
    string? Intent,
    bool? Resume,
    Guid? RetrySessionId,
    string[]? WordIds
);
