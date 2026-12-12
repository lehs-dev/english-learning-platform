internal sealed record AddInstructionBlock(
    Guid Revision,
    string Text,
    bool RequiresAcknowledgment = false
);
