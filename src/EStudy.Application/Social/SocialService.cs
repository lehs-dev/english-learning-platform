using EStudy.Application.Common;
using EStudy.Domain.Social;

namespace EStudy.Application.Social;

public sealed class SocialService(
    IPlatformSession session,
    ISocialStore store,
    TimeProvider clock
)
{
    public async Task<IReadOnlyList<Friendship>> RelationshipsAsync(
        Guid actorId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await RequireLearnerAsync(actorId, ct);
        var result = await store.RelationshipsAsync(actorId, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<Friendship> RequestAsync(
        Guid actorId,
        Guid otherId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var pair = await LockPairAsync(actorId, otherId, true, ct);
        var friendship = await store.FriendshipAsync(pair, ct);
        var utc = clock.GetUtcNow().UtcDateTime;
        if (friendship is null)
        {
            friendship = Friendship.Request(actorId, otherId, utc);
            store.Add(friendship);
        }
        else
            friendship.RequestAgain(actorId, utc);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return friendship;
    }

    public Task<Friendship> AcceptAsync(
        Guid actorId,
        Guid otherId,
        byte[] stamp,
        CancellationToken ct
    ) =>
        ChangeAsync(
            actorId,
            otherId,
            stamp,
            (f, utc) => f.Accept(actorId, utc),
            ct
        );

    public Task<Friendship> DeclineAsync(
        Guid actorId,
        Guid otherId,
        byte[] stamp,
        CancellationToken ct
    ) =>
        ChangeAsync(
            actorId,
            otherId,
            stamp,
            (f, utc) => f.Decline(actorId, utc),
            ct
        );

    public Task<Friendship> RemoveAsync(
        Guid actorId,
        Guid otherId,
        byte[] stamp,
        CancellationToken ct
    ) =>
        ChangeAsync(
            actorId,
            otherId,
            stamp,
            (f, utc) => f.Remove(actorId, utc),
            ct
        );

    public Task<Friendship> BlockAsync(
        Guid actorId,
        Guid otherId,
        byte[] stamp,
        CancellationToken ct
    ) =>
        ChangeAsync(
            actorId,
            otherId,
            stamp,
            (f, utc) => f.Block(actorId, utc),
            ct
        );

    public Task<Friendship> UnblockAsync(
        Guid actorId,
        Guid otherId,
        byte[] stamp,
        CancellationToken ct
    ) =>
        ChangeAsync(
            actorId,
            otherId,
            stamp,
            (f, utc) => f.Unblock(actorId, utc),
            ct
        );

    private async Task<Friendship> ChangeAsync(
        Guid actorId,
        Guid otherId,
        byte[] stamp,
        Action<Friendship, DateTime> change,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var pair = await LockPairAsync(actorId, otherId, false, ct);
        var friendship = await RequireFriendshipAsync(pair, ct);
        if (!friendship.Stamp.AsSpan().SequenceEqual(stamp))
            throw new UseCaseException(
                409,
                "social.stale_friendship",
                "The friendship changed. Reload and try again."
            );
        change(friendship, clock.GetUtcNow().UtcDateTime);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return friendship;
    }

    public Task<DirectMessage> SendAsync(
        Guid actorId,
        Guid otherId,
        Guid clientId,
        string body,
        CancellationToken ct
    ) =>
        ReceiptRetry.RunAsync(
            session,
            () => SendOnceAsync(actorId, otherId, clientId, body, ct),
            ct
        );

    private async Task<DirectMessage> SendOnceAsync(
        Guid actorId,
        Guid otherId,
        Guid clientId,
        string body,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var pair = await LockPairAsync(actorId, otherId, false, ct);
        var friendship = await RequireFriendshipAsync(pair, ct);
        friendship.RequireConversation(actorId);
        var message = await store.SentAsync(actorId, clientId, ct);
        if (message is null)
        {
            message = DirectMessage.Send(
                friendship,
                actorId,
                clientId,
                body,
                clock.GetUtcNow().UtcDateTime
            );
            store.Add(message);
            await session.SaveAsync(ct);
        }
        else if (!message.Matches(pair, body))
            throw new UseCaseException(
                409,
                "social.conflicting_request",
                "This client ID was used for a different message."
            );
        await tx.CommitAsync(ct);
        return message;
    }

    public async Task<DirectMessage> ReadAsync(
        Guid actorId,
        Guid otherId,
        long messageId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var pair = await LockPairAsync(actorId, otherId, false, ct);
        var friendship = await RequireFriendshipAsync(pair, ct);
        var message = await store.MessageAsync(pair, messageId, ct)
            ?? throw new UseCaseException(
                404,
                "social.message_not_found",
                "Message not found."
            );
        message.MarkRead(friendship, actorId, clock.GetUtcNow().UtcDateTime);
        await session.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return message;
    }

    public async Task<IReadOnlyList<DirectMessage>> HistoryAsync(
        Guid actorId,
        Guid otherId,
        long? beforeId,
        int take,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var pair = await LockPairAsync(actorId, otherId, false, ct);
        var friendship = await RequireFriendshipAsync(pair, ct);
        friendship.RequireConversation(actorId);
        var messages = await store.HistoryAsync(
            pair,
            beforeId,
            Math.Clamp(take, 1, 100),
            ct
        );
        await tx.CommitAsync(ct);
        return messages;
    }

    private async Task<Friendship> RequireFriendshipAsync(
        FriendPair pair,
        CancellationToken ct
    ) =>
        await store.FriendshipAsync(pair, ct)
        ?? throw new UseCaseException(
            404,
            "social.friendship_not_found",
            "Friendship not found."
        );

    private async Task<FriendPair> LockPairAsync(
        Guid actorId,
        Guid otherId,
        bool requesting,
        CancellationToken ct
    )
    {
        var pair = FriendPair.Between(actorId, otherId);
        // Consistent order also serializes reuse of a sender's client ID across different conversations.
        await session.LockAsync($"learner:{pair.LowId:D}", ct);
        await session.LockAsync($"learner:{pair.HighId:D}", ct);
        await RequireLearnerAsync(actorId, ct);
        var allowsRequests = await RequireLearnerAsync(otherId, ct);
        if (requesting && !allowsRequests)
            throw new UseCaseException(
                403,
                "social.requests_disabled",
                "This learner does not accept friend requests."
            );
        return pair;
    }

    private async Task<bool> RequireLearnerAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        await session.RequireAsync(learnerId, "social.use", ct);
        return await store.FriendRequestsAllowedAsync(learnerId, ct)
            ?? throw new UseCaseException(
                403,
                "social.learner_required",
                "An active learner profile is required."
            );
    }
}
