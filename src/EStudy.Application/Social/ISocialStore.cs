using EStudy.Domain.Social;

namespace EStudy.Application.Social;

public interface ISocialStore
{
    Task<bool?> FriendRequestsAllowedAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<Friendship?> FriendshipAsync(FriendPair pair, CancellationToken ct);
    Task<DirectMessage?> SentAsync(
        Guid senderId,
        Guid clientId,
        CancellationToken ct
    );
    Task<DirectMessage?> MessageAsync(
        FriendPair pair,
        long messageId,
        CancellationToken ct
    );
    Task<IReadOnlyList<DirectMessage>> HistoryAsync(
        FriendPair pair,
        long? beforeId,
        int take,
        CancellationToken ct
    );
    Task<IReadOnlyList<Friendship>> RelationshipsAsync(
        Guid actorId,
        CancellationToken ct
    );
    void Add(Friendship friendship);
    void Add(DirectMessage message);
}
