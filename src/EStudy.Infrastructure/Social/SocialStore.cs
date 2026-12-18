using EStudy.Application.Social;
using EStudy.Domain.Identity.Profiles;
using EStudy.Domain.Social;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Social;

internal sealed class SocialStore(PlatformDbContext db) : ISocialStore
{
    public Task<bool?> FriendRequestsAllowedAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db.Set<AccountProfile>()
            .Where(p => p.UserId == learnerId && p.State == "Active")
            .Select(p =>
                p.AccountKind == "Teacher"
                    ? (bool?)true
                    : db.Set<LearnerProfile>()
                        .Where(l => l.UserId == p.UserId)
                        .Select(l => (bool?)l.AllowFriendRequests)
                        .FirstOrDefault()
            )
            .SingleOrDefaultAsync(ct);

    public Task<Friendship?> FriendshipAsync(
        FriendPair pair,
        CancellationToken ct
    ) =>
        db.Set<Friendship>()
            .SingleOrDefaultAsync(
                f => f.LowId == pair.LowId && f.HighId == pair.HighId,
                ct
            );

    public Task<DirectMessage?> SentAsync(
        Guid senderId,
        Guid clientId,
        CancellationToken ct
    ) =>
        db.Set<DirectMessage>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                m => m.SenderId == senderId && m.ClientId == clientId,
                ct
            );

    public Task<DirectMessage?> MessageAsync(
        FriendPair pair,
        long messageId,
        CancellationToken ct
    ) => Conversation(pair).SingleOrDefaultAsync(m => m.Id == messageId, ct);

    public async Task<IReadOnlyList<DirectMessage>> HistoryAsync(
        FriendPair pair,
        long? beforeId,
        int take,
        CancellationToken ct
    ) =>
        await Conversation(pair)
            .AsNoTracking()
            .Where(m => beforeId == null || m.Id < beforeId)
            .OrderByDescending(m => m.Id)
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Friendship>> RelationshipsAsync(
        Guid actorId,
        CancellationToken ct
    ) =>
        await (
            from f in db.Set<Friendship>().AsNoTracking()
            join p in db.Set<AccountProfile>()
                on (f.LowId == actorId ? f.HighId : f.LowId) equals p.UserId
            where
                (f.LowId == actorId || f.HighId == actorId)
                && p.AccountKind != "Admin"
                && p.State == "Active"
            orderby f.ChangedAt descending
            select f
        ).ToListAsync(ct);

    private IQueryable<DirectMessage> Conversation(FriendPair pair) =>
        db.Set<DirectMessage>()
            .Where(m => m.LowId == pair.LowId && m.HighId == pair.HighId);

    public void Add(Friendship friendship) => db.Add(friendship);

    public void Add(DirectMessage message) => db.Add(message);
}
