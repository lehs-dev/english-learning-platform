internal sealed record ReturnCourseForChangesRequest(
    Guid Revision,
    string Note,
    Guid? ReviewRequestId = null
);
