internal sealed record SuspensionInput(
    Guid ExpectedAccountId,
    Guid Revision,
    bool Suspend,
    string Reason
);
