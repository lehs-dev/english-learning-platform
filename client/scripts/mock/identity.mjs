import { createHash } from 'node:crypto';
import {
  example,
  uuid,
  fail,
  deny,
  requireStamp,
  update,
  pick,
} from './contract.mjs';
const password = value => createHash('sha256').update(value).digest('hex');
export const claims = {
  Learner: [
    'study.learn',
    'social.use',
    'class.join',
    'teacher.apply',
    'comment.write',
  ],
  Teacher: [
    'class.create',
    'class.submit.own',
    'class.manage.own',
    'lesson.edit.own',
    'lesson.publish.own',
    'comment.moderate.own',
    'comment.write',
    'social.use',
  ],
  Admin: [
    'admin.access',
    'teacher.manage',
    'accounts.manage',
    'roles.manage',
    'class.approve',
    'class.hide',
    'lesson.hide',
    'analytics.read',
    'audit.read',
    'engagement.xp.reverse',
    'selfstudy.edit',
    'selfstudy.publish',
    'lesson.read.all',
    'lesson.edit.all',
    'lesson.publish.all',
    'comment.moderate.all',
    'comment.write',
  ],
};
export const person = u =>
  pick(u.session, 'userId displayName handle publicCode avatarUrl');
export function changeRole(user, role) {
  user.session.onboardingRequired = false;
  update(user.session, {
    accountKind: role,
    permissions: [...claims[role]],
    nextStep: { Admin: 'Admin', Teacher: 'Teach', Learner: 'Learn' }[role],
  });
}
export function register(db, b, role, verified = false) {
  if (db.users.some(u => u.email === b.email))
    fail(409, 'account.already_exists');
  if (db.users.some(u => u.session.handle === b.handle))
    fail(409, 'auth.handle_taken');
  const fixture = b.email === example('A02', 'firstLesson', 0).email;
  const session = {
    ...example('A04', 'onboarding'),
    handle: b.handle,
    displayName: b.displayName,
    emailVerified: verified,
    nextStep: verified ? 'Onboarding' : 'VerifyEmail',
  };
  if (!fixture)
    Object.assign(session, {
      userId: uuid(),
      publicCode: db.id().padStart(8, '0'),
    });
  const user = {
    session,
    state: 'Active',
    fixture,
    email: b.email,
    password: password(b.password ?? uuid()),
    groupIds: [],
    entries: [],
    attempts: [],
    decks: [],
    cards: [],
    enrollments: [],
    notifications: [],
    education: b.education,
    bio: b.bio,
  };

  if (role) changeRole(user, role);
  db.users.push(user);
  return user;
}
export function seed(db) {
  for (const name of ['Teacher', 'Admin', 'Learner']) {
    const handle = name.toLowerCase();
    const user = register(
      db,
      {
        handle,
        displayName: {
          Teacher: 'Minh Anh',
          Admin: 'Quản trị viên',
          Learner: 'Hoài An',
        }[name],
        email: handle + '@example.test',
        password: example('A03', 'firstLesson', 0).password,
      },
      name,
      true
    );
    if (name === 'Teacher') {
      user.education = 'Cử nhân Sư phạm tiếng Anh';
      user.bio =
        'Mình dạy giao tiếp qua tình huống hằng ngày, từ hỏi đường đến thuyết trình trong công việc.';
    }
    if (name === 'Learner') {
      user.day = example('P05');
      user.preferences = {
        currentLevel: 'A2',
        targetLevel: 'B1',
        minutesPerDay: 30,
        accent: 'US',
        utcOffset: '+07:00',
        inRanking: true,
        allowFriendRequests: true,
        stamp: uuid(),
        onboardedAt: new Date().toISOString(),
      };
      user.cards = example('V09', 'decks').items;
      user.decks = [
        { deckId: '7', title: 'Đi làm' },
        { deckId: '8', title: 'Thi B1' },
      ];
    }
  }
}
export function revoke(db, user) {
  db.emit(user.session.userId, 'AccessChanged');
  // All tabs holding this cookie must see the same anonymous antiforgery state.
  for (const s of db.sessions.values())
    if (s.user === user) {
      s.user = null;
      s.csrf = uuid();
      delete s.google;
      delete s.transfer;
    }
  delete user.device;
}
export function identity({
  id,
  user,
  body: b,
  db,
  reply,
  session,
  rotate,
  res,
  query,
}) {
  const found = db.users.find(u => u.email === b.email);
  function mail(u, kind) {
    const token =
      u.fixture && kind === 'A06' && !u.sent
        ? example('A06', 'firstLesson', 0).token
        : uuid();
    u.sent = true;
    db.tokens.set(token, { u, kind, expires: Date.now() + 900000 });
    session.mail = token;
  }
  function redirect(path) {
    res.writeHead(302, { Location: path });
    res.end();
  }
  switch (id) {
    case 'A01':
      return reply({ token: session.csrf });
    case 'A02': {
      const u = register(db, b);
      mail(u, 'A06');
      return reply(pick(u.session, 'userId nextStep'));
    }
    case 'A03':
      if (!found || found.password !== password(b.password))
        fail(401, 'auth.invalid_credentials');
      if (found.state !== 'Active') fail(403, 'account.suspended');
      rotate(found);
      return reply(found.session);
    case 'A04':
      return reply(user.session);
    case 'A05':
      if (user.device?.sid === session.id) delete user.device;
      rotate(null);
      return reply();
    case 'A06':
    case 'A08': {
      const info = db.tokens.get(b.token);
      if (!info || info.kind !== id || info.expires < Date.now())
        fail(422, 'auth.invalid_token');
      db.tokens.delete(b.token);
      if (id === 'A06')
        Object.assign(info.u.session, {
          emailVerified: true,
          nextStep: 'Onboarding',
        });
      else {
        info.u.password = password(b.password);
        revoke(db, info.u);
      }
      return reply();
    }
    case 'A07':
    case 'A14':
      if (found && (id === 'A07' || !found.session.emailVerified))
        mail(found, id === 'A07' ? 'A08' : 'A06');
      return reply();
    case 'A09':
      requireStamp(user.session, b.expectedStamp);
      return reply(
        update(
          user.session,
          Object.fromEntries(
            Object.entries(b).filter(([k]) => k !== 'expectedStamp')
          )
        )
      );
    case 'A10':
      return reply({ preferences: user.preferences ?? null });
    case 'A11': {
      const { expectedStamp, ...patch } = b;
      requireStamp(user.preferences, expectedStamp);
      return reply(update(user.preferences, patch));
    }
    case 'A12':
      session.google = { state: uuid(), expires: Date.now() + 300000 };
      return redirect(
        '/api/v2/auth/google/callback?code=local&state=' + session.google.state
      );
    case 'A13': {
      const g = session.google;
      if (
        !g ||
        g.state !== query.state ||
        g.expires < Date.now() ||
        query.code !== 'local' ||
        g.pending
      )
        return redirect('/auth/error');
      g.pending = true;
      const linked = db.users.find(u => u.google);
      if (linked) {
        delete session.google;
        rotate(linked);
        return redirect('/auth/complete');
      }
      return redirect(
        db.users.some(u => u.email === 'google@example.test')
          ? '/auth/google/verify-account'
          : '/auth/google/register'
      );
    }
    case 'A15':
    case 'A16': {
      if (!session.google?.pending || session.google.expires < Date.now())
        fail(409, 'auth.link_expired');
      if (id === 'A15' && user.email !== 'google@example.test') deny();
      const u =
        id === 'A15'
          ? user
          : register(db, { ...b, email: 'google@example.test' }, null, true);
      u.google = true;
      delete session.google;
      rotate(u);
      return reply(
        id === 'A15' ? u.session : pick(u.session, 'userId nextStep')
      );
    }
  }
}
