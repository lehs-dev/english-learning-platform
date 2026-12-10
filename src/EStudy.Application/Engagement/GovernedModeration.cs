namespace EStudy.Application.Engagement;

public sealed record ModerationGrant(Guid Id, string Kind, int Delta, DateTimeOffset OccurredAt, bool Reversed);
public sealed record ModerationView(Guid LearnerId, IReadOnlyList<ModerationGrant> Grants, Guid? CurrentEventId, bool Excluded, int Page, bool HasMore);
public sealed record ReversalReceipt(Guid Id, Guid OriginalGrantId, int Delta, DateTimeOffset OccurredAt);
public sealed record ExclusionReceipt(Guid Id, bool Excluded);

public interface IGovernedModeration
{
    Task<ModerationView> ReadAsync(Guid learnerId, int page, CancellationToken ct);
    Task<ReversalReceipt> ReverseAsync(Guid learnerId, Guid originalId, Guid requestId, string reason, CancellationToken ct);
    Task<ExclusionReceipt> ChangeAsync(Guid learnerId, Guid requestId, Guid? expectedEventId, bool exclude, string reason, CancellationToken ct);
}
