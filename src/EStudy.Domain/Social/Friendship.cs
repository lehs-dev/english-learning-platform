using EStudy.Domain.Common;

namespace EStudy.Domain.Social;

public sealed class Friendship
{
    private Friendship() { }

    public Guid LowId { get; private set; }
    public Guid HighId { get; private set; }
    public Guid RequestedBy { get; private set; }
    public string State { get; private set; } = null!;
    public Guid ChangedBy { get; private set; }
    public DateTime RequestedAt { get; private set; }
    public DateTime ChangedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static Friendship Request(Guid sender, Guid recipient, DateTime utc)
    {
        var pair = FriendPair.Between(sender, recipient);
        var friendship = new Friendship
        {
            LowId = pair.LowId,
            HighId = pair.HighId,
            RequestedBy = sender,
            RequestedAt = utc,
        };
        friendship.Change("Pending", sender, utc);
        return friendship;
    }

    public void RequestAgain(Guid sender, DateTime utc)
    {
        if (State is not ("Declined" or "Removed"))
            throw InvalidTransition();
        Change("Pending", sender, utc);
        RequestedBy = sender;
        RequestedAt = utc;
    }

    public void Accept(Guid actor, DateTime utc) =>
        Respond(actor, "Accepted", utc);

    public void Decline(Guid actor, DateTime utc) =>
        Respond(actor, "Declined", utc);

    private void Respond(Guid actor, string response, DateTime utc)
    {
        if (State != "Pending" || actor == RequestedBy)
            throw InvalidTransition();
        Change(response, actor, utc);
    }

    public void Remove(Guid actor, DateTime utc)
    {
        if (
            State != "Accepted"
            && !(State == "Pending" && actor == RequestedBy)
        )
            throw InvalidTransition();
        Change("Removed", actor, utc);
    }

    public void Block(Guid actor, DateTime utc)
    {
        if (State == "Blocked")
            throw InvalidTransition();
        Change("Blocked", actor, utc);
    }

    public void Unblock(Guid actor, DateTime utc)
    {
        if (State != "Blocked" || actor != ChangedBy)
            throw InvalidTransition();
        // Unblocking does not restore consent to exchange messages.
        Change("Removed", actor, utc);
    }

    public void RequireConversation(Guid actor)
    {
        RequireMember(actor);
        if (State != "Accepted")
            throw new DomainException(
                "social.not_friends",
                "Only accepted friends can exchange messages."
            );
    }

    private void Change(string next, Guid actor, DateTime utc)
    {
        RequireMember(actor);
        if (utc.Kind != DateTimeKind.Utc || utc < ChangedAt)
            throw new DomainException(
                "social.invalid_time",
                "A current UTC timestamp is required."
            );
        State = next;
        ChangedBy = actor;
        ChangedAt = utc;
    }

    private void RequireMember(Guid actor)
    {
        if (actor != LowId && actor != HighId)
            throw new DomainException(
                "social.not_member",
                "The caller is outside this friendship."
            );
    }

    private static DomainException InvalidTransition() =>
        new(
            "social.invalid_transition",
            "The friendship does not permit this action."
        );
}
