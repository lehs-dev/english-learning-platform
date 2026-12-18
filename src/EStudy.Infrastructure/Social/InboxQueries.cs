using EStudy.Application.Social;
using EStudy.Domain.Identity.Profiles;
using EStudy.Domain.Social;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Social;

internal sealed class InboxQueries(PlatformDbContext db) : IInboxQueries
{
    public Task<AccountProfile?> PersonAsync(
        Guid actor,
        string term,
        CancellationToken ct
    ) =>
        db.Set<AccountProfile>()
            .AsNoTracking()
            .Where(p =>
                p.UserId != actor
                && p.State == "Active"
                && (p.Handle == term || p.PublicCode == term)
                && p.AccountKind != "Admin"
                && !db.Set<Friendship>()
                    .Any(f =>
                        f.State == "Blocked"
                        && (
                            (f.LowId == p.UserId && f.HighId == actor)
                            || (f.HighId == p.UserId && f.LowId == actor)
                        )
                    )
            )
            .FirstOrDefaultAsync(ct);

    public Task<List<DirectMessage>> MessagesAsync(
        Guid actor,
        Guid peer,
        CancellationToken ct
    ) =>
        db.Set<DirectMessage>()
            .AsNoTracking()
            .Where(m =>
                (m.LowId == actor && m.HighId == peer)
                || (m.LowId == peer && m.HighId == actor)
            )
            .OrderByDescending(m => m.Id)
            .ToListAsync(ct);

    public Task<long> LastAsync(Guid actor, CancellationToken ct) =>
        db
            .Database.SqlQuery<long>(
                $"SELECT ISNULL(MAX(Id),CONVERT(bigint,0)) AS [Value] FROM social.Events WHERE Recipient={actor}"
            )
            .SingleAsync(ct);

    public Task ReadAsync(Guid actor, long id, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE social.Events SET ReadAt=COALESCE(ReadAt,SYSUTCDATETIME()) WHERE Id={id} AND Recipient={actor}",
            ct
        );

    public Task<List<InboxEvent>> EventsAsync(
        Guid actor,
        long after,
        bool notices,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<InboxEvent>(
                $"""
SELECT e.Id,e.Kind,e.Peer,e.MessageId,e.CreatedAt,e.ReadAt,m.SenderId,m.ClientId,m.Body,m.SentAt
FROM social.Events e LEFT JOIN social.Messages m ON m.Id=e.MessageId
WHERE e.Recipient={actor} AND e.Id>{after}
AND ({notices}=0 OR e.Kind IN ('Friendship','Message'))
AND (e.Kind IN ('AccessChanged','ConversationHidden') OR EXISTS(
 SELECT 1 FROM social.Friendships f JOIN app.vRolePermissions p ON p.UserId=e.Peer AND p.PermissionCode='social.use'
 JOIN app.vRolePermissions a ON a.UserId=e.Recipient AND a.PermissionCode='social.use'
 WHERE ((f.LowId=e.Peer AND f.HighId=e.Recipient) OR (f.HighId=e.Peer AND f.LowId=e.Recipient))
 AND (f.State='Accepted' OR (e.Kind='Friendship' AND f.State='Pending'))))
ORDER BY e.Id
"""
            )
            .ToListAsync(ct);
}
