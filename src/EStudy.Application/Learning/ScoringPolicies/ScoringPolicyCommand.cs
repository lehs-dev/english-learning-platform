namespace EStudy.Application.Learning;

public sealed record ScoringPolicyCommand(
    Guid AccountId,
    Guid? Revision,
    decimal? Threshold,
    string Reason,
    Guid? ExpectedActiveId = null,
    Guid? ExpectedActiveRevision = null
);
