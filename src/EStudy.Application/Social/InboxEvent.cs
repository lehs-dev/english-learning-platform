namespace EStudy.Application.Social;

public sealed record InboxEvent(
    long Id,
    string Kind,
    Guid? Peer,
    long? MessageId,
    DateTime CreatedAt,
    DateTime? ReadAt,
    Guid? SenderId,
    Guid? ClientId,
    string? Body,
    DateTime? SentAt
);
