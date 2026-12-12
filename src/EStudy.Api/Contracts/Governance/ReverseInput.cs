internal sealed record ReverseInput(
    Guid ExpectedAccountId,
    Guid OriginalGrantId,
    Guid RequestId,
    string Reason
);
