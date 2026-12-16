internal sealed record ExcludeLeaderboardRequest(
    Guid ExpectedAccountId,
    Guid RequestId,
    Guid? ExpectedEventId,
    bool Exclude,
    string Reason
);
