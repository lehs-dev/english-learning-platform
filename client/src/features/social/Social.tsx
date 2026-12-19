import { useEffect, useState, useRef } from 'react';
import { List, Remote, Status, Search, fields } from '../../shared/ui/Remote';
import { useAccount } from '../../shared/api/session';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import {
  request,
  urlFor,
  sessionEvents,
  type Schema,
} from '../../shared/api/v2';
import { go } from '../../shared/navigation/useHashRoute';
const events = new EventTarget();
export function useClassReviews(refresh: () => void) {
  useEffect(() => {
    function changed(e: Event) {
      const live = (e as CustomEvent<Schema['LiveEvent']>).detail;
      if (
        live.kind === 'NotificationCreated' &&
        live.notification.kind === 'ClassReview'
      )
        refresh();
    }
    events.addEventListener('live', changed);
    events.addEventListener('reconnect', refresh);
    return () => {
      events.removeEventListener('live', changed);
      events.removeEventListener('reconnect', refresh);
    };
  }, [refresh]);
}
export function useEvents() {
  const { user } = useAccount();
  const unread = useQuery(
    'listNotifications',
    user?.emailVerified && !user.onboardingRequired
      ? { query: { unreadOnly: true, limit: 1 } }
      : null
  );
  const refresh = unread.reload;
  useEffect(() => {
    if (!user?.emailVerified || user.onboardingRequired) return;
    const source = new EventSource(urlFor('subscribeEvents'), {
      withCredentials: true,
    });
    const seen = new Set<string>();
    let disconnected = false;
    const controller = new AbortController();
    const verifySession = () => {
      request('getSession', { signal: controller.signal })
        .then(s => {
          if (
            !controller.signal.aborted &&
            (s.userId !== user.userId ||
              s.accountKind !== user.accountKind ||
              s.onboardingRequired !== user.onboardingRequired ||
              !s.emailVerified ||
              [...s.permissions].sort().join() !==
                [...user.permissions].sort().join())
          )
            sessionEvents.dispatchEvent(new Event('invalidate'));
        })
        .catch(e => {
          if (!controller.signal.aborted && [401, 403].includes(e.status))
            sessionEvents.dispatchEvent(new Event('invalidate'));
        });
    };
    source.onerror = () => {
      disconnected = true;
      verifySession();
    };
    source.onopen = () => {
      if (disconnected) {
        events.dispatchEvent(new Event('reconnect'));
        refresh();
      }
      disconnected = false;
    };
    function receive(e: MessageEvent) {
      let live: Schema['LiveEvent'];
      try {
        live = JSON.parse(e.data);
      } catch {
        return;
      }
      if (
        live.eventId !== e.lastEventId ||
        live.kind !== e.type ||
        seen.has(live.eventId)
      )
        return;
      seen.add(live.eventId);
      if (seen.size > 1000) seen.delete(seen.values().next().value!);
      if (live.kind === 'AccessChanged') {
        // SQL broadcasts lease replacement to both browsers, including the
        // one that just acquired it. Check identity and device separately.
        verifySession();
        sessionEvents.dispatchEvent(new Event('device-change'));
        return;
      }
      if (
        live.kind === 'NotificationCreated' ||
        live.kind === 'ConversationHidden'
      )
        refresh();
      events.dispatchEvent(new CustomEvent('live', { detail: live }));
    }
    for (const kind of [
      'MessageCreated',
      'ConversationHidden',
      'NotificationCreated',
      'AccessChanged',
    ])
      source.addEventListener(kind, receive as EventListener);
    events.addEventListener('read', refresh);
    return () => {
      controller.abort();
      source.close();
      events.removeEventListener('read', refresh);
    };
  }, [user, refresh]);
  return !!unread.value?.items.length;
}
type Message = Schema['Message'];
export function distinctMessages(items: Message[]) {
  return items.filter(
    (m, i) =>
      items.findIndex(
        x => x.messageId === m.messageId || x.clientId === m.clientId
      ) === i
  );
}
export function Social({ page, id }: { page: string; id?: string }) {
  const { user, can } = useAccount(),
    job = useCommand(),
    [q, search] = useState('');
  const [rev, set] = useState(0),
    reload = () => set(n => n + 1);
  const [newest, add] = useState<Message[]>([]),
    [hidden, hide] = useState(false);
  const chats = page === 'chat' && can('social.use');
  const list = useQuery('listConversations', chats ? {} : null);
  const messages = useQuery(
    'listMessages',
    chats && id && !hidden ? { path: { otherId: id } } : null
  );
  const [older, append] = useState<Message[]>([]),
    [cursor, more] = useState<string | null>();
  const bottom = useRef<HTMLDivElement>(null);
  useEffect(() => {
    function refresh() {
      reload();
      list.reload();
      messages.reload();
      append([]);
      more(undefined);
      add([]);
    }
    function live(e: Event) {
      const x = (e as CustomEvent<Schema['LiveEvent']>).detail;
      if (x.kind === 'ConversationHidden') {
        if (id === x.otherId) {
          hide(true);
          add([]);
          append([]);
          go('/chat');
        }
        refresh();
      } else if (x.kind === 'MessageCreated' && can('social.use')) {
        reload();
        list.reload();
        if (id === x.otherId) add(ms => distinctMessages([...ms, x.message]));
      } else reload();
    }
    events.addEventListener('live', live);
    events.addEventListener('reconnect', refresh);
    return () => {
      events.removeEventListener('live', live);
      events.removeEventListener('reconnect', refresh);
    };
  }, [page, id]);
  useEffect(() => {
    if (id) bottom.current?.scrollIntoView({ block: 'nearest' });
  }, [newest, id]);
  if (page === 'notifications')
    return (
      <section className="sheet">
        <h1>Thông báo</h1>
        <Status job={job} />
        <List
          key={rev}
          id="listNotifications"
          input={{}}
          render={n => (
            <article
              className="bar"
              key={n.notificationId}
            >
              <div>
                <h2>{n.title}</h2>
                <small>{new Date(n.createdAt).toLocaleString('vi')}</small>
              </div>
              {!n.readAt && (
                <button
                  onClick={() =>
                    job.run(
                      'readNotification',
                      { path: { notificationId: n.notificationId }, body: {} },
                      () => {
                        reload();
                        events.dispatchEvent(new Event('read'));
                      }
                    )
                  }
                >
                  Đánh dấu đã xem
                </button>
              )}
              {n.kind === 'Message' && can('social.use') && (
                <a href="#/chat">Tin nhắn</a>
              )}
              {n.kind === 'Friendship' && can('social.use') && (
                <a href="#/friends">Bạn bè</a>
              )}
            </article>
          )}
        />
      </section>
    );
  if (chats)
    return (
      <section className="sheet">
        <h1>Tin nhắn</h1>
        {!id || hidden ? (
          <List
            key={rev}
            id="listConversations"
            input={{}}
            render={c => (
              <a
                key={c.other.userId}
                href={'#/chat/' + c.other.userId}
              >
                {c.other.displayName}
                <p>{c.lastMessage?.body}</p>
              </a>
            )}
          />
        ) : (
          <Remote data={messages}>
            {m => {
              const nextCursor = cursor === undefined ? m.nextCursor : cursor;
              return (
                <>
                  <h2>
                    {list.value?.items.find(c => c.other.userId === id)?.other
                      .displayName ?? 'Hội thoại'}
                  </h2>
                  {nextCursor && (
                    <button
                      disabled={job.busy}
                      onClick={() =>
                        job.run(
                          'listMessages',
                          {
                            path: { otherId: id },
                            query: { cursor: nextCursor },
                          },
                          r => {
                            append([...older, ...r.items]);
                            more(r.nextCursor);
                          }
                        )
                      }
                    >
                      Xem tin cũ
                    </button>
                  )}
                  <div
                    className="messages"
                    role="log"
                  >
                    {distinctMessages([...older, ...m.items, ...newest])
                      .sort((a, b) => a.sentAt.localeCompare(b.sentAt))
                      .map(x => (
                        <p
                          className={
                            x.senderId === user?.userId ? 'outgoing' : ''
                          }
                          key={x.messageId}
                        >
                          {x.body}
                        </p>
                      ))}
                    <div ref={bottom} />
                  </div>
                  <form
                    className="bar"
                    onSubmit={e => {
                      const form = e.currentTarget,
                        body = fields(e)('message');
                      if (body)
                        job.run(
                          'sendMessage',
                          { path: { otherId: id }, body: { body } },
                          r => {
                            add(ms => distinctMessages([...ms, r]));
                            form.reset();
                          }
                        );
                    }}
                  >
                    <input
                      required
                      name="message"
                      placeholder="Viết tin nhắn…"
                      aria-label="Tin nhắn"
                      autoComplete="off"
                      disabled={job.busy}
                      maxLength={3000}
                    />
                    <button
                      className="primary"
                      disabled={job.busy}
                    >
                      Gửi
                    </button>
                  </form>
                </>
              );
            }}
          </Remote>
        )}
        <Status job={job} />
      </section>
    );
  return (
    <section className="paper pink">
      <h2>Bạn bè.</h2>
      <p>
        Tên tìm bạn　<b>@{user?.handle}</b> · {user?.publicCode}
      </p>
      <Search
        label="@tên hoặc mã số"
        onSearch={search}
        required
      />
      <Status job={job} />
      {q && (
        <List
          id="findPerson"
          input={{ query: { q } }}
          render={p => (
            <div
              className="bar"
              key={p.userId}
            >
              {p.displayName} · @{p.handle} · {p.publicCode}
              {p.userId !== user?.userId && (
                <button
                  onClick={() =>
                    job.run(
                      'requestFriendship',
                      { path: { otherId: p.userId }, body: {} },
                      () => {
                        search('');
                        reload();
                      }
                    )
                  }
                >
                  Kết bạn
                </button>
              )}
            </div>
          )}
        />
      )}
      <List
        id="listFriendships"
        key={rev}
        input={{}}
        render={f => {
          const otherId = f.other.userId,
            outgoing = f.requestedBy === user?.userId;
          const actions: Schema['FriendAction'][] =
            f.state === 'Accepted'
              ? ['Unfriend', 'Block']
              : f.state === 'Pending'
                ? outgoing
                  ? ['Cancel', 'Block']
                  : ['Accept', 'Decline', 'Block']
                : f.state === 'Blocked'
                  ? ['Unblock']
                  : ['Block'];
          return (
            <article key={otherId}>
              <h2>
                {f.other.displayName} · @{f.other.handle}
              </h2>
              <div className="bar">
                {f.state === 'Accepted' && (
                  <a href={'#/chat/' + otherId}>Nhắn tin</a>
                )}
                {actions.map(action => (
                  <button
                    key={action}
                    disabled={job.busy}
                    onClick={() =>
                      job.run(
                        'changeFriendship',
                        {
                          path: { otherId },
                          body: { action, expectedStamp: f.stamp },
                        },
                        reload
                      )
                    }
                  >
                    {
                      {
                        Accept: 'Đồng ý',
                        Decline: 'Từ chối',
                        Cancel: 'Hủy lời mời',
                        Unfriend: 'Hủy kết bạn',
                        Block: 'Chặn',
                        Unblock: 'Bỏ chặn',
                      }[action]
                    }
                  </button>
                ))}
              </div>
            </article>
          );
        }}
      />
    </section>
  );
}
