internal sealed record PathSelectionInput(
    Guid VersionId,
    Guid ExpectedAccountId,
    Guid? ExpectedSelectionId
);
