using EStudy.Domain.Common;

namespace EStudy.Domain.Social;

public sealed class DirectMessage
{
    private DirectMessage() { }

    public long Id { get; private set; }
    public Guid LowId { get; private set; }
    public Guid HighId { get; private set; }
    public Guid SenderId { get; private set; }
    public Guid ClientId { get; private set; }
    public string Body { get; private set; } = null!;
    public DateTime SentAt { get; private set; }
    public DateTime? ReadAt { get; private set; }

    public static DirectMessage Send(
        Friendship friendship,
        Guid sender,
        Guid clientId,
        string body,
        DateTime utc
    )
    {
        friendship.RequireConversation(sender);
        if (
            clientId == Guid.Empty
            || string.IsNullOrWhiteSpace(body)
            || body.Length > 3000
        )
            throw new DomainException(
                "social.invalid_message",
                "A client ID and a message of up to 3000 characters are required."
            );
        if (utc.Kind != DateTimeKind.Utc || utc < friendship.ChangedAt)
            throw new DomainException(
                "social.invalid_time",
                "Cannot send before acceptance."
            );
        return new DirectMessage
        {
            LowId = friendship.LowId,
            HighId = friendship.HighId,
            SenderId = sender,
            ClientId = clientId,
            Body = body,
            SentAt = utc,
        };
    }

    public bool Matches(FriendPair pair, string body) =>
        LowId == pair.LowId && HighId == pair.HighId && Body == body;

    public void MarkRead(Friendship friendship, Guid reader, DateTime utc)
    {
        friendship.RequireConversation(reader);
        if (
            friendship.LowId != LowId
            || friendship.HighId != HighId
            || reader == SenderId
        )
            throw new DomainException(
                "social.not_recipient",
                "Only the recipient may mark this message as read."
            );
        if (utc.Kind != DateTimeKind.Utc || utc < SentAt)
            throw new DomainException(
                "social.invalid_time",
                "Cannot read before sending."
            );
        ReadAt ??= utc;
    }
}
