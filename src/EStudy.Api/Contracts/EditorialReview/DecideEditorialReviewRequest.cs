internal sealed record DecideEditorialReviewRequest(
    Guid Revision,
    Guid? ReviewRequestId = null
);
