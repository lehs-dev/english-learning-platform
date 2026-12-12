internal sealed record PublishCourseVersionRequest(
    Guid Revision,
    Guid? ReviewRequestId = null,
    Guid? ExpectedActiveVersionId = null
);
