import { social, setupSocial, accepted } from './social.mjs';
import { admin, setupAdmin } from './admin.mjs';
import { studio } from './studio.mjs';
import { setupClasses, classes, guard } from './classes.mjs';
import { catalog, vocabulary, explore, asset } from './catalog.mjs';
import { createHash } from 'node:crypto';
import { routes } from '../routes.mjs';
import {
  definitions,
  validate,
  uuid,
  fail,
  deny,
  missing,
  example,
  pick,
  now,
} from './contract.mjs';
import { identity, seed } from './identity.mjs';
import { learning } from './learning.mjs';
const digest = input => createHash('sha256').update(input).digest('hex');
async function read(req, op) {
  if (!op.requestBody) return {};
  const multipart = op.requestBody.content['multipart/form-data'];
  if (
    !req.headers['content-type']?.startsWith(
      multipart ? 'multipart/form-data' : 'application/json'
    )
  )
    fail(415, 'media.unsupported');
  let body;
  try {
    const response = new Response(req, { headers: req.headers });
    body = multipart
      ? Object.fromEntries(await response.formData())
      : await response.json();
  } catch {
    fail(400, 'request.invalid');
  }
  if (multipart && !(body.file instanceof File)) fail(422, 'validation.failed');
  if (!op.body(multipart ? { ...body, file: body.file.name } : body))
    fail(422, 'validation.failed');
  return body;
}
function authorize(op, user) {
  const rule = op['x-access'];
  if (['public', 'optional', 'google'].includes(rule)) return;
  if (!user) fail(401, 'session.expired');
  if (user.state !== 'Active') fail(403, 'account.suspended');
  const { permissions, accountKind, nextStep, emailVerified } = user.session;
  if (
    rule.startsWith('admin:') &&
    (accountKind !== 'Admin' ||
      !permissions.includes('admin.access') ||
      !permissions.includes(rule.slice(6)))
  )
    deny();
  if (['teacher', 'owner'].includes(rule) && accountKind !== 'Teacher') deny();
  if (rule === 'social' && !permissions.includes('social.use')) deny();
  if (['learner', 'verified', 'attempt', 'enrolled'].includes(rule)) {
    if (accountKind !== 'Learner') deny();
    if (!emailVerified) fail(403, 'account.email_unverified');
    if (rule !== 'verified' && nextStep !== 'Learn')
      fail(403, 'learner.onboarding_required');
  }
  const claim =
    {
      C05: 'class.join',
      C10: 'comment.write',
      T02: 'teacher.apply',
      T04: 'class.create',
      T06: 'class.submit.own',
    }[op.id] ??
    (op.id.startsWith('L') || op.id === 'V12' ? 'study.learn' : null);
  if (claim && !permissions.includes(claim)) deny();
}
export function mockServer({
  today = () => example('P05').studyDate,
  clock = Date.now,
  configure,
} = {}) {
  let serial = 10000;
  const db = {
    today,
    clock,
    id: () => String(++serial),
    users: [],
    sessions: new Map(),
    receipts: new Map(),
    blocked: new Set(),
    cursors: new Map(),
    events: [],
    streams: new Set(),
    settings: {
      minutesPerDayOptions: example('P12', 'options').minutesPerDayOptions,
      stamp: uuid(),
    },
    tokens: new Map(),
  };
  db.emit = (
    recipient,
    kind,
    otherId = null,
    message = null,
    notification = null,
    only = null
  ) => {
    const event = {
      eventId: db.id(),
      kind,
      occurredAt: now(),
      otherId,
      message,
      notification,
    };
    const entry = { recipient, only, event };
    db.events.push(entry);
    for (const stream of db.streams) stream.send(entry);
  };
  seed(db);
  catalog(db);
  setupClasses(db);
  setupAdmin(db);
  setupSocial(db);
  configure?.(db);
  return async function middleware(req, res, next) {
    const url = new URL(req.url, 'http://localhost');
    if (url.pathname === '/__mail') {
      const s = db.sessions.get(
        req.headers.cookie?.match(/estudyMock=([^;]+)/)?.[1]
      );
      const mail = db.tokens.get(s?.mail);
      res.writeHead(200, {
        'Content-Type': 'text/html;charset=utf-8',
        'Cache-Control': 'no-store',
      });
      return res.end(
        mail
          ? '<a href="/' +
              (mail.kind === 'A06' ? 'confirm-email' : 'reset-password') +
              '#token=' +
              s.mail +
              '">Mở liên kết EStudy</a>'
          : 'Không có thư mới.'
      );
    }
    if (
      req.method === 'GET' &&
      ['/api/v3/teacher/topics', '/api/v3/admin/editorial-topics'].includes(
        url.pathname
      )
    ) {
      const user = db.sessions.get(
        req.headers.cookie?.match(/estudyMock=([^;]+)/)?.[1]
      )?.user;
      const allowed =
        user?.state === 'Active' &&
        user.session.emailVerified &&
        (url.pathname.startsWith('/api/v3/teacher/')
          ? user.session.accountKind === 'Teacher'
          : user.session.accountKind === 'Admin' &&
            user.session.permissions.includes('selfstudy.edit'));
      res.writeHead(allowed ? 200 : 403, {
        'Content-Type': 'application/json',
        'Cache-Control': 'no-store',
      });
      return res.end(
        JSON.stringify(
          allowed
            ? {
                items: db.topics.map(({ topicId, title }) => ({
                  topicId,
                  title,
                })),
              }
            : { code: 'platform.forbidden' }
        )
      );
    }
    if (!url.pathname.startsWith('/api/v2/')) return next();
    res.setHeader('Cache-Control', 'private, no-store');
    try {
      const op = definitions.find(
        o => o.method === req.method && o.match.test(url.pathname)
      );
      if (!op) missing();
      const id = op.id;
      const path = op.match.exec(url.pathname).groups ?? {};
      const query = Object.fromEntries(url.searchParams);
      if (query.q !== undefined) query.q = query.q.trim();
      const sid = req.headers.cookie?.match(/(?:^|; *)estudyMock=([^;]+)/)?.[1];
      let session = db.sessions.get(sid);
      function rotate(user) {
        if (session) db.sessions.delete(session.id);
        session = { id: uuid(), user, csrf: uuid(), google: session?.google };
        db.sessions.set(session.id, session);
        res.setHeader(
          'Set-Cookie',
          'estudyMock=' + session.id + '; Path=/; HttpOnly; SameSite=Lax'
        );
      }
      if (!session) rotate(null);
      const user = session.user;
      authorize(op, user);
      if (req.method !== 'GET' && req.headers['x-csrf-token'] !== session.csrf)
        fail(403, 'csrf.invalid');
      for (const param of op.params) {
        const map =
          param.in === 'path'
            ? path
            : param.in === 'query'
              ? query
              : req.headers;
        const name =
          param.in === 'header' ? param.name.toLowerCase() : param.name;
        if (map[name] === undefined && !param.required) continue;
        if (
          param.schema.type === 'boolean' &&
          ['true', 'false'].includes(map[name])
        )
          map[name] = map[name] === 'true';
        if ((name === 'limit' || name === 'difficulty') && map[name])
          map[name] = Number(map[name]);
        if (
          !param.validate(map[name]) ||
          (param.schema.$ref?.endsWith('/Id') &&
            BigInt(map[name]) > 9223372036854775807n)
        )
          fail(400, 'request.invalid');
      }
      const body = await read(req, op);
      if (!db.sessions.has(session.id) || session.user !== user)
        fail(401, 'session.expired');
      authorize(op, user);
      const key = req.headers['idempotency-key'];
      const stamp = req.headers['if-match']?.slice(1, -1) ?? body.expectedStamp;
      const account = user?.session.userId;
      const receipt = routes[op.operationId].key ? account + ':' + key : null;
      const fingerprint = digest(
        JSON.stringify([op.method, req.url, stamp, body])
      );
      function page(items, extra = {}) {
        const { cursor, limit = 20, ...filters } = query;
        const tag = digest(
          JSON.stringify([account, url.pathname, limit, filters])
        );
        const previous = db.cursors.get(cursor);
        if (cursor && previous?.tag !== tag) fail(400, 'request.invalid');
        const start = previous?.index ?? 0,
          end = start + limit;
        const nextCursor = end < items.length ? uuid() : null;
        if (nextCursor) db.cursors.set(nextCursor, { index: end, tag });
        return { ...extra, items: items.slice(start, end), nextCursor };
      }
      function send(status, result) {
        const json = result === undefined ? undefined : JSON.stringify(result);
        validate(op, status, json && JSON.parse(json));
        if (json) res.setHeader('Content-Type', 'application/json');
        res.statusCode = status;
        res.end(json);
      }
      function reply(result, status = Number(Object.keys(op.responses)[0])) {
        if (receipt)
          db.receipts.set(receipt, {
            fingerprint,
            status,
            result: structuredClone(result),
          });
        send(status, result);
      }
      if (
        user &&
        op['x-study-device'] &&
        (user.device?.sid !== session.id || user.device.until <= db.clock())
      )
        deny();
      const ctx = {
        id,
        db,
        req,
        res,
        session,
        user,
        account,
        rotate,
        path,
        query,
        body,
        key,
        stamp,
        page,
        reply,
      };
      guard(ctx);
      if (['S06', 'S07'].includes(id) && !accepted(db, account, path.otherId))
        deny();
      if (
        id[0] === 'S' &&
        !['S11', 'S10', 'S09'].includes(id) &&
        !user.session.permissions.includes('social.use')
      )
        deny();
      if (id === 'T02' && !user.session.permissions.includes('teacher.apply'))
        deny();
      if (receipt && db.receipts.has(receipt)) {
        const old = db.receipts.get(receipt);
        if (old.fingerprint !== fingerprint) fail(409, 'request.key_conflict');
        if (
          id === 'L01' &&
          (!user.attempts.some(
            a => a.view.attempt.attemptId === old.result.attemptId
          ) ||
            db.blocked.has(old.result.versionId))
        )
          missing();
        if (
          id === 'C05' &&
          old.result.enrollmentId !== ctx.membership?.enrollmentId
        )
          fail(409, 'class.enrollment_changed');
        if (
          ['C10', 'C12'].includes(id) &&
          !db.comments.some(
            c => c.commentId === old.result.commentId && c.state === 'Visible'
          )
        )
          missing();
        return send(old.status, old.result);
      }
      if (
        [
          'T11',
          'T12',
          'T13',
          'T14',
          'T15',
          'T16',
          'T17',
          'T19',
          'T22',
        ].includes(id)
      )
        return await studio(ctx);
      if (
        id[0] === 'C' ||
        [
          'T01',
          'T02',
          'T03',
          'T04',
          'T05',
          'T06',
          'T07',
          'T08',
          'T09',
          'T10',
          'T18',
          'T20',
          'T21',
        ].includes(id)
      )
        return classes(ctx);
      if (id[0] === 'M') return await admin(ctx);
      if (id[0] === 'V') return vocabulary(ctx);
      if (['P01', 'P02', 'P03', 'P04'].includes(id)) return explore(ctx);
      if (id === 'L04') {
        const a = user.attempts.find(
          a => a.view.attempt.attemptId === path.attemptId
        );
        if (!a?.view.blocks.some(b => b.assetId === path.assetId)) missing();
        return asset(ctx, path.assetId);
      }
      if (id[0] === 'A') return identity(ctx);
      if (id[0] === 'P' || id[0] === 'L') return learning(ctx);
      if (id[0] === 'S' && id !== 'S11') return social(ctx);
      if (id === 'S11') {
        res.writeHead(200, {
          'Content-Type': 'text/event-stream',
          Connection: 'keep-alive',
        });
        res.write(': connected\n\n');
        const stream = {
          send({ recipient, event, only }) {
            if (recipient !== account || (only && only !== session.id)) return;
            if (!db.sessions.has(session.id) || session.user !== user)
              return res.end();
            if (
              event.kind === 'MessageCreated' &&
              !accepted(db, recipient, event.otherId)
            )
              return;
            if (
              event.notification &&
              !user.notifications.some(
                n => n.notificationId === event.notification.notificationId
              )
            )
              return;
            res.write(
              'id: ' +
                event.eventId +
                '\nevent: ' +
                event.kind +
                '\ndata: ' +
                JSON.stringify(event) +
                '\n\n'
            );
          },
        };
        db.streams.add(stream);
        const pos = db.events.findIndex(
          e => e.event.eventId === req.headers['last-event-id']
        );
        if (pos >= 0) db.events.slice(pos + 1).forEach(stream.send);
        const beat = setInterval(
          () =>
            db.sessions.has(session.id) ? res.write(': ping\n\n') : res.end(),
          15000
        );
        res.on('close', () => {
          db.streams.delete(stream);
          clearInterval(beat);
        });
        return;
      }
      missing();
    } catch (error) {
      if (!error.problem) console.error(error.message);
      const problem = error.problem ?? {
        status: 500,
        code: 'server.unavailable',
        title: 'Mock contract mismatch',
        traceId: uuid(),
        errors: {},
      };
      res.writeHead(problem.status, {
        'Content-Type': 'application/problem+json',
      });
      res.end(JSON.stringify(problem));
    }
  };
}
