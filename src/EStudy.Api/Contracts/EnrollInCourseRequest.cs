internal sealed record EnrollInCourseRequest(
    Guid CourseVersionId,
    Guid? ExpectedAccountId = null
);
