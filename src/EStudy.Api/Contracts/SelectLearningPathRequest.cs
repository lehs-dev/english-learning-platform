internal sealed record SelectLearningPathRequest(
    Guid VersionId,
    Guid ExpectedAccountId,
    Guid? ExpectedSelectionId
);
