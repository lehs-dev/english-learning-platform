internal sealed record UpdateCourseLessonRequest(
    Guid Revision,
    string Title,
    string Instruction
);
