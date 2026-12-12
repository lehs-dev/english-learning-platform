internal sealed record ReverseXpRequest(
    Guid ExpectedAccountId,
    Guid OriginalGrantId,
    Guid RequestId,
    string Reason
);
