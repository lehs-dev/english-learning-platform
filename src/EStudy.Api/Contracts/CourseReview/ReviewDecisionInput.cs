internal sealed record ReviewDecisionInput(
    Guid Revision,
    Guid? ReviewRequestId = null
);
