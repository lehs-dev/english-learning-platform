using System.Security.Claims;
using System.Text.Json;
using EStudy.Application.Identity.Profiles;
using EStudy.Application.Identity.V2;
using EStudy.Application.Social;
using EStudy.Domain.Identity.Profiles;
using EStudy.Domain.Social;
using static V2Call;

internal static class V2InboxEndpoints
{
    private static object Person(AccountProfile p) =>
        new
        {
            p.UserId,
            p.Handle,
            p.PublicCode,
            p.DisplayName,
            p.AvatarUrl,
        };

    private static object? Message(DirectMessage? m) =>
        m == null
            ? null
            : new
            {
                messageId = Str(m.Id),
                m.SenderId,
                m.ClientId,
                m.Body,
                sentAt = Utc(m.SentAt),
            };

    private static object Notice(InboxEvent x) =>
        new
        {
            notificationId = Str(x.Id),
            x.Kind,
            title = x.Kind == "Message" ? "Tin nhắn mới" : "Cập nhật kết bạn",
            targetType = x.Kind == "Message" ? "Conversation" : "Friendship",
            targetId = x.Peer.ToString(),
            createdAt = Utc(x.CreatedAt),
            readAt = Utc(x.ReadAt),
        };

    private static Guid Peer(V2Call c, Friendship f) =>
        f.LowId == c.Actor ? f.HighId : f.LowId;

    private static async Task<object> Other(V2Call c, Friendship f) =>
        Person(
            await c.Get<IProfileStore>().AccountAsync(Peer(c, f), c.Ct)
                ?? throw Missing()
        );

    private static async Task<object> Relationship(V2Call c, Friendship f) =>
        new
        {
            other = await Other(c, f),
            f.RequestedBy,
            f.State,
            changedAt = Utc(f.ChangedAt),
            f.Stamp,
        };

    private static Guid Target(V2Call c) => Guid.Parse(c.Route("otherId"));

    private static Task Check(V2Call c) =>
        c.Get<SocialService>().HistoryAsync(c.Actor, Target(c), null, 1, c.Ct);

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "findPerson", async c =>
        {
            var term = c.Query("q")?.Trim().TrimStart('@');
            if (string.IsNullOrWhiteSpace(term))
                throw Invalid();
            var p = await c.Get<IInboxQueries>()
                .PersonAsync(c.Actor, term, c.Ct);
            return c.Page<object>(p == null ? [] : [Person(p)]);
        });
        V2Call.Map(api, "listFriendships", async c =>
        {
            var all = await c.Get<SocialService>()
                .RelationshipsAsync(c.Actor, c.Ct);
            var (rows, nextCursor) = c.Slice(
                all.Where(f =>
                    (f.State != "Blocked" || f.ChangedBy == c.Actor)
                    && (c.Query("state") == null || c.Query("state") == f.State)
                    && (
                        c.Query("direction") == null
                        || (f.RequestedBy == c.Actor ? "Outgoing" : "Incoming")
                            == c.Query("direction")
                    )
                )
            );
            var items = new List<object>();
            foreach (var row in rows)
                items.Add(await Relationship(c, row));
            return new { items, nextCursor };
        });
        V2Call.Map(api, "requestFriendship", async c =>
        {
            var old = await c.Get<ISocialStore>()
                .FriendshipAsync(FriendPair.Between(c.Actor, Target(c)), c.Ct);
            if (old?.State is "Pending" or "Accepted")
                return await Relationship(c, old);
            c.Status = 201;
            return await Relationship(
                c,
                await c.Get<SocialService>()
                    .RequestAsync(c.Actor, Target(c), c.Ct)
            );
        });
        V2Call.Map(api, "changeFriendship", async c =>
        {
            var s = c.Get<SocialService>();
            var id = Target(c);
            var a = c.Actor;
            var ct = c.Ct;
            var stamp = c.Stamp;
            return await Relationship(
                c,
                await (
                    c.Text("action") switch
                    {
                        "Accept" => s.AcceptAsync(a, id, stamp, ct),
                        "Decline" => s.DeclineAsync(a, id, stamp, ct),
                        "Cancel" or "Unfriend" => s.RemoveAsync(
                            a,
                            id,
                            stamp,
                            ct
                        ),
                        "Block" => s.BlockAsync(a, id, stamp, ct),
                        "Unblock" => s.UnblockAsync(a, id, stamp, ct),
                        _ => throw Invalid(),
                    }
                )
            );
        });
        V2Call.Map(api, "listConversations", async c =>
        {
            var rows = await c.Get<SocialService>()
                .RelationshipsAsync(c.Actor, c.Ct);
            var results = new List<(DateTime? date, object row)>();
            foreach (var f in rows.Where(f => f.State == "Accepted"))
            {
                var last = (
                    await c.Get<SocialService>()
                        .HistoryAsync(c.Actor, Peer(c, f), null, 1, c.Ct)
                ).FirstOrDefault();
                results.Add(
                    (
                        last?.SentAt,
                        new
                        {
                            other = await Other(c, f),
                            lastMessage = Message(last),
                        }
                    )
                );
            }
            return c.Page(
                results.OrderByDescending(x => x.date).Select(x => x.row)
            );
        });
        V2Call.Map(api, "listMessages", async c =>
        {
            await Check(c);
            return c.Page(
                (
                    await c.Get<IInboxQueries>()
                        .MessagesAsync(c.Actor, Target(c), c.Ct)
                ).Select(Message)
            );
        });
        V2Call.Map(
            api,
            "sendMessage",
            async c =>
            {
                c.Status = 201;
                return Message(
                    await c.Get<SocialService>()
                        .SendAsync(
                            c.Actor,
                            Target(c),
                            c.Key,
                            c.Text("body"),
                            c.Ct
                        )
                );
            },
            (c, _) => Check(c)
        );
        V2Call.Map(api, "listNotifications", async c =>
            c.Page(
                (
                    await c.Get<IInboxQueries>()
                        .EventsAsync(c.Actor, 0, true, c.Ct)
                )
                    .Where(x =>
                        c.Query("unreadOnly") != "true" || x.ReadAt == null
                    )
                    .OrderByDescending(x => x.Id)
                    .Select(Notice)
            )
        );
        V2Call.Map(api, "readNotification", async c =>
        {
            var store = c.Get<IInboxQueries>();
            var id = c.Id("notificationId");
            await store.ReadAsync(c.Actor, id, c.Ct);
            return Notice(
                (
                    await store.EventsAsync(c.Actor, id - 1, true, c.Ct)
                ).FirstOrDefault(x => x.Id == id) ?? throw Missing()
            );
        });
        api.MapGet("/me/events", Stream)
            .RequireAuthorization()
            .WithName("subscribeEvents");
    }

    private static async Task Stream(
        HttpContext http,
        IInboxQueries inbox,
        IV2IdentityStore identity,
        CancellationToken ct
    )
    {
        var user = Guid.Parse(
            http.User.FindFirstValue(ClaimTypes.NameIdentifier)!
        );
        var stamp = http.User.FindFirstValue(
            V2AuthenticationSchemes.SecurityStampClaim
        )!;
        var after = long.TryParse(
            http.Request.Headers["Last-Event-ID"],
            out var id
        )
            ? id
            : await inbox.LastAsync(user, ct);
        http.Response.ContentType = "text/event-stream";
        http.Response.Headers.CacheControl = "no-store";
        while (
            !ct.IsCancellationRequested
            && await identity.IsCurrentAsync(user, stamp, ct)
        )
        {
            await http.Response.WriteAsync(": connected\n\n", ct);
            foreach (var x in await inbox.EventsAsync(user, after, false, ct))
            {
                var kind = x.Kind switch
                {
                    "Message" => "MessageCreated",
                    "Friendship" => "NotificationCreated",
                    _ => x.Kind,
                };
                var data = JsonSerializer.Serialize(
                    new
                    {
                        eventId = Str(x.Id),
                        kind,
                        occurredAt = Utc(x.CreatedAt),
                        otherId = kind == "NotificationCreated" ? null : x.Peer,
                        message = x.MessageId == null
                            ? null
                            : new
                            {
                                messageId = Str(x.MessageId),
                                x.SenderId,
                                x.ClientId,
                                x.Body,
                                sentAt = Utc(x.SentAt),
                            },
                        notification = kind == "NotificationCreated"
                            ? Notice(x)
                            : null,
                    },
                    JsonSerializerOptions.Web
                );
                await http.Response.WriteAsync(
                    $"id: {x.Id}\nevent: {kind}\ndata: {data}\n\n",
                    ct
                );
                after = x.Id;
            }
            await http.Response.Body.FlushAsync(ct);
            await Task.Delay(2000, ct);
        }
    }
}
