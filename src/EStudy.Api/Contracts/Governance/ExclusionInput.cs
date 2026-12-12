internal sealed record ExclusionInput(
    Guid ExpectedAccountId,
    Guid RequestId,
    Guid? ExpectedEventId,
    bool Exclude,
    string Reason
);
