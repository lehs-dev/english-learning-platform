internal sealed record AddLessonInstructionRequest(
    Guid Revision,
    string Text,
    bool RequiresAcknowledgment = false
);
