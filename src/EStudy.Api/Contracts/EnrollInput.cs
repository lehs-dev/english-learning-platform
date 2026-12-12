internal sealed record EnrollInput(
    Guid CourseVersionId,
    Guid? ExpectedAccountId = null
);
