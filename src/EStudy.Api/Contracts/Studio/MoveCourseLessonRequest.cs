internal sealed record MoveCourseLessonRequest(
    Guid Revision,
    Guid SectionId,
    int? Position = null
);
