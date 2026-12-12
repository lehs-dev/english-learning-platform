internal sealed record ReturnInput(
    Guid Revision,
    string Note,
    Guid? ReviewRequestId = null
);
