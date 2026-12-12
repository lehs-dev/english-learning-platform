namespace EStudy.Application.Engagement;

public sealed record ReversalReceipt(
    Guid Id,
    Guid OriginalGrantId,
    int Delta,
    DateTimeOffset OccurredAt
);
