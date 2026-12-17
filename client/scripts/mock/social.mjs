import {
  uuid,
  now,
  update,
  requireStamp,
  deny,
  missing,
  invalid,
} from './contract.mjs';
import { person } from './identity.mjs';
export function setupSocial(db) {
  db.pairs = [];
  db.notify = (recipient, kind, targetId, title) => {
    const u = db.users.find(x => x.session.userId === recipient);
    if (!u) return;
    const n = {
      notificationId: db.id(),
      kind,
      title,
      targetType: kind,
      targetId,
      createdAt: now(),
      readAt: null,
    };
    u.notifications.unshift(n);
    db.emit(recipient, 'NotificationCreated', null, null, n);
  };
}
const other = (pair, me) => pair.users.find(u => u.session.userId !== me);
export function accepted(db, me, otherId) {
  return db.pairs.some(
    p =>
      p.users.some(u => u.session.userId === me) &&
      other(p, me).session.userId === otherId &&
      p.state === 'Accepted' &&
      p.users.every(
        u =>
          u.state === 'Active' && u.session.permissions.includes('social.use')
      )
  );
}
export function social(ctx) {
  const {
    user,
    db,
    id,
    account,
    body: b,
    query: q,
    reply,
    page,
    path: { otherId, notificationId },
    stamp,
    key,
  } = ctx;
  const pairs = db.pairs.filter(p => p.users.includes(user));
  const u = db.users.find(
    u =>
      u.session.userId === otherId &&
      u.state === 'Active' &&
      u.session.permissions.includes('social.use')
  );
  let pair = pairs.find(p => other(p, account) === u);
  const show = p => ({
    other: person(other(p, account)),
    state: p.state,
    requestedBy: p.requestedBy,
    stamp: p.stamp,
    changedAt: p.changedAt,
  });
  switch (id) {
    case 'S01':
      return reply(
        page(
          db.users
            .filter(
              u =>
                u.state === 'Active' &&
                u.session.permissions.includes('social.use') &&
                ['@' + u.session.handle, u.session.publicCode].includes(q.q)
            )
            .map(person)
        )
      );
    case 'S02':
      return reply(
        page(
          pairs
            .filter(
              p =>
                (p.state !== 'Blocked' || p.blocker === account) &&
                (!q.state || q.state === p.state) &&
                (!q.direction ||
                  (q.direction === 'Outgoing') === (p.requestedBy === account))
            )
            .map(show)
        )
      );
    case 'S03': {
      if (
        !u ||
        u === user ||
        u.preferences?.allowFriendRequests === false ||
        pair?.state === 'Blocked'
      )
        deny();
      if (pair?.state === 'Pending') return reply(show(pair), 200);
      if (pair?.state === 'Accepted') invalid();
      if (!pair) {
        pair = { users: [user, u], messages: [] };
        db.pairs.push(pair);
      }
      update(pair, {
        requestedBy: account,
        state: 'Pending',
        changedAt: now(),
      });
      db.notify(otherId, 'Friendship', account, 'Bạn có lời mời kết bạn');
      return reply(show(pair), 201);
    }
    case 'S04': {
      requireStamp(pair, stamp);
      const mine = pair.requestedBy === account;
      const state = {
        Pending: mine
          ? { Cancel: 'Removed', Block: 'Blocked' }
          : { Accept: 'Accepted', Decline: 'Declined', Block: 'Blocked' },
        Accepted: { Unfriend: 'Removed', Block: 'Blocked' },
        Blocked: pair.blocker === account ? { Unblock: 'Removed' } : {},
        Removed: { Block: 'Blocked' },
        Declined: { Block: 'Blocked' },
      }[pair.state][b.action];
      if (!state) invalid();
      update(pair, {
        state,
        changedAt: now(),
        blocker: state === 'Blocked' ? account : null,
      });
      if (state === 'Accepted')
        db.notify(otherId, 'Friendship', account, 'Đã trở thành bạn bè');
      if (['Removed', 'Blocked'].includes(state))
        for (const x of pair.users) {
          const me = x.session.userId,
            who = other(pair, me).session.userId;
          x.notifications = x.notifications.filter(
            n => n.kind !== 'Message' || n.targetId !== who
          );
          db.emit(me, 'ConversationHidden', who);
        }
      return reply(show(pair));
    }
    case 'S05':
      return reply(
        page(
          pairs
            .filter(p =>
              accepted(db, account, other(p, account).session.userId)
            )
            .map(p => ({
              other: person(other(p, account)),
              lastMessage: p.messages[0] ?? null,
            }))
            .sort((a, b) =>
              (b.lastMessage?.sentAt ?? '').localeCompare(
                a.lastMessage?.sentAt ?? ''
              )
            )
        )
      );
    case 'S06':
      return reply(page(pair.messages));
    case 'S07': {
      const m = {
        messageId: db.id(),
        clientId: key,
        senderId: account,
        body: b.body,
        sentAt: now(),
      };
      pair.messages.unshift(m);
      db.emit(account, 'MessageCreated', otherId, m);
      db.emit(otherId, 'MessageCreated', account, m);
      db.notify(otherId, 'Message', account, 'Bạn có tin nhắn mới');
      return reply(m);
    }
    case 'S09':
      return reply(
        page(user.notifications.filter(n => !q.unreadOnly || !n.readAt))
      );
    case 'S10': {
      const n = user.notifications.find(
        n => n.notificationId === notificationId
      );
      if (!n) missing();
      n.readAt ??= now();
      return reply(n);
    }
  }
}
