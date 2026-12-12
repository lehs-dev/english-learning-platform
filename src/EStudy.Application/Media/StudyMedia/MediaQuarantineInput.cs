namespace EStudy.Application.Media;

public sealed record MediaQuarantineInput(
    Guid ExpectedAccountId,
    Guid Revision,
    string? Reason
);
