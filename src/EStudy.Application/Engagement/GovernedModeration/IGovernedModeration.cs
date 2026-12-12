namespace EStudy.Application.Engagement;

public interface IGovernedModeration
{
    Task<ModerationView> ReadAsync(
        Guid learnerId,
        int page,
        CancellationToken ct
    );
    Task<ReversalReceipt> ReverseAsync(
        Guid learnerId,
        Guid originalId,
        Guid requestId,
        string reason,
        CancellationToken ct
    );
    Task<ExclusionReceipt> ChangeAsync(
        Guid learnerId,
        Guid requestId,
        Guid? expectedEventId,
        bool exclude,
        string reason,
        CancellationToken ct
    );
}
