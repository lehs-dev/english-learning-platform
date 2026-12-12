internal sealed record ReorderCourseItemsRequest(
    Guid Revision,
    IReadOnlyList<Guid> Ids
);
