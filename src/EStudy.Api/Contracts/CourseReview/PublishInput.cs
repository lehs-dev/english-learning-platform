internal sealed record PublishInput(
    Guid Revision,
    Guid? ReviewRequestId = null,
    Guid? ExpectedActiveVersionId = null
);
