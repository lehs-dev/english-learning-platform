internal sealed record AddLesson(
    Guid Revision,
    string Title,
    string Instruction,
    Guid? SectionId = null
);
