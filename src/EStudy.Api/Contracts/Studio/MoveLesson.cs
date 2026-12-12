internal sealed record MoveLesson(
    Guid Revision,
    Guid SectionId,
    int? Position = null
);
