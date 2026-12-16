internal sealed record AddCourseLessonRequest(
    Guid Revision,
    string Title,
    string Instruction,
    Guid? SectionId = null
);
