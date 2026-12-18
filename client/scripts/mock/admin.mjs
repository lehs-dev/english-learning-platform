import { withdraw } from './calendar.mjs';
import { daily } from './learning.mjs';
import readXlsxFile from 'read-excel-file/node';
import {
  uuid,
  now,
  date,
  nextDay,
  example,
  fail,
  deny,
  missing,
  invalid,
  requireStamp,
  update,
  pick,
} from './contract.mjs';
import { claims, changeRole, revoke, register } from './identity.mjs';
import { match, pathInfo } from './catalog.mjs';
const account = u => ({
  ...pick(u.session, 'userId displayName handle publicCode accountKind stamp'),
  state: u.state,
  groupIds: u.groupIds,
});
function groups(db, u) {
  update(u.session, {
    permissions: [
      ...new Set(
        db.groups
          .filter(g => u.groupIds.includes(g.groupId))
          .flatMap(g => g.permissions)
      ),
    ],
  });
  db.emit(u.session.userId, 'AccessChanged');
}
export function setupAdmin(db) {
  db.groups = [
    {
      groupId: '1',
      name: 'Quản trị hệ thống',
      permissions: claims.Admin,
      stamp: uuid(),
    },
  ];
  db.users[1].groupIds = ['1'];
  db.audit = [];
  db.imports = [];
}
const pathVersion = p => ({
  ...pathInfo(p),
  ...pick(p, 'state publishedAt stamp'),
});
export async function admin(ctx) {
  const {
    id,
    user,
    account: actor,
    db,
    query: q,
    path,
    body: b,
    stamp,
    page,
    course: c,
  } = ctx;
  const can = k => user.session.permissions.includes(k);
  const u = db.users.find(u => u.session.userId === path.userId);
  const lesson = db.studio.find(l => l.lessonId === path.lessonId);
  const reply = (value, status) => {
    if (ctx.req.method !== 'GET')
      db.audit.unshift({
        eventId: db.id(),
        actorId: actor,
        action: id,
        targetType: 'Administration',
        targetId:
          Object.values(path)[0] ?? value?.userId ?? value?.groupId ?? id,
        reason: b.reason ?? null,
        occurredAt: now(),
      });
    return ctx.reply(value, status);
  };
  const bad = () => fail(422, 'validation.failed');
  const pending = db.reviews.filter(
    r => r.isCurrent && r.outcome === 'Pending'
  );
  switch (id) {
    case 'M01':
      return reply(
        page(db.applications.filter(a => !q.state || q.state === a.state))
      );
    case 'M02': {
      const a = db.applications.find(a => a.userId === path.userId);
      if (actor === path.userId) deny();
      requireStamp(a, stamp);
      const state = {
        Pending: { Approve: 'Active', Reject: 'Rejected' },
        Active: { Suspend: 'Suspended' },
        Suspended: { Reinstate: 'Active' },
      }[a.state]?.[b.decision];
      if (!state) invalid();
      if (state === 'Active') {
        changeRole(u, 'Teacher');
        u.education = a.education;
        u.bio = a.bio;
      }
      if (state === 'Suspended') u.session.permissions = [];
      if (state !== 'Rejected') {
        u.state = state;
        revoke(db, u);
      }
      return reply(
        update(a, { state, reason: b.reason ?? null, decidedAt: now() })
      );
    }
    case 'M03':
      return reply(
        page(
          db.reviews.filter(
            r =>
              (!q.state || r.outcome === q.state) &&
              (!q.classId || r.classId === q.classId)
          )
        )
      );
    case 'M04': {
      const r = c?.currentReview;
      if (!r || r.reviewId !== path.reviewId || r.outcome !== 'Pending')
        invalid();
      requireStamp(r, stamp);
      const yes = b.decision === 'Approve';
      update(c, {
        effectiveState: yes ? 'Closed' : 'Returned',
        gate: 'Closed',
      });
      db.notify?.(
        c.teacherId,
        'ClassReview',
        c.classId,
        yes ? 'Lớp đã được duyệt' : 'Lớp cần chỉnh sửa'
      );
      return reply(
        update(r, {
          outcome: yes ? 'Approved' : 'Returned',
          reason: b.reason ?? null,
          decidedAt: now(),
        })
      );
    }
    case 'M05':
      requireStamp(c, stamp);
      if (b.hidden)
        for (const x of db.users)
          if (x.enrollments.some(e => e.classId === c.classId))
            db.emit(x.session.userId, 'AccessChanged');
      return reply(update(c, { effectiveState: b.hidden ? 'Hidden' : c.gate }));
    case 'M06':
    case 'M07': {
      const l = db.lessons.find(l => l.lessonId === path.lessonId);
      if (id === 'M06') {
        requireStamp(lesson, stamp);
        update(lesson, { visibility: b.visibility });
        if (l) l.hidden = b.visibility !== 'Active';
      } else {
        const v = db.versions.find(
          v =>
            v.version.lessonId === path.lessonId &&
            v.version.versionId === path.versionId
        );
        requireStamp(v?.version, stamp);
        update(v.version, { state: 'Blocked' });
        db.blocked.add(path.versionId);
      }
      for (const x of db.users) {
        if (x.attempts.some(a => a.view.attempt.lessonId === path.lessonId))
          db.emit(x.session.userId, 'AccessChanged');
        if (l && (l.hidden || l.versionId === path.versionId) && x.day) {
          withdraw(db, x, l);
          daily(db, x);
        }
      }
      return reply();
    }
    case 'M08': {
      const pathKey = b.pathKey ?? uuid(),
        lessonIds = b.groups.flatMap(g => g.items.map(i => i.lessonId));
      const p = {
        ...b,
        pathKey,
        lessonIds,
        pathId: db.id(),
        versionNo: db.paths.filter(x => x.pathKey === pathKey).length + 1,
        topicId: b.topicId ?? null,
        accent: b.accent ?? null,
        state: 'Draft',
        publishedAt: null,
        stamp: uuid(),
      };
      db.paths.push(p);
      return reply(pathVersion(p));
    }
    case 'M09': {
      const p = db.paths.find(x => x.pathId === path.pathId);
      requireStamp(p, stamp);
      if (p.pathKey !== b.pathKey || p.state !== 'Draft') invalid();
      if (
        p.lessonIds.some(
          id =>
            !db.lessons.some(l => l.lessonId === id && !l.classId && !l.hidden)
        )
      )
        bad();
      for (const e of p.vocabularyItems ?? []) {
        if (
          !db.imports.some(i =>
            i.rows.some(
              r =>
                r.state === 'Approved' &&
                r.wordId === e.wordId &&
                r.level === e.level &&
                e.topicIds.every(t => r.topicIds.includes(t))
            )
          )
        )
          bad();
      }
      return reply(
        pathVersion(update(p, { state: 'Live', publishedAt: now() }))
      );
    }
    case 'M10':
      return reply(
        page(
          db.users
            .filter(
              u =>
                (!q.role || q.role === u.session.accountKind) &&
                (!q.state || q.state === u.state) &&
                match(u.session.displayName + ' ' + u.session.handle, q.q)
            )
            .map(account)
        )
      );
    case 'M11':
      requireStamp(u?.session, stamp);
      u.state = b.state;
      update(u.session, {});
      revoke(db, u);
      return reply(account(u));
    case 'M12':
      return reply({ groups: db.groups, assignablePermissions: claims.Admin });
    case 'M13':
      return reply(
        page(
          db.audit.filter(
            a =>
              (!q.actorId || a.actorId === q.actorId) &&
              (!q.action || q.action === a.action)
          )
        )
      );
    case 'M14': {
      const target = db.users.find(u =>
        u.entries.some(e => e.eventId === path.grantId)
      );
      if (!target) missing();
      const original = target.entries.find(e => e.eventId === path.grantId);
      if (
        original.points <= 0 ||
        target.entries.some(e => e.originalGrantId === path.grantId)
      )
        invalid();
      const entry = {
        eventId: db.id(),
        kind: 'Reversal',
        points: -original.points,
        studyDate: date,
        awardedAt: now(),
        lessonId: null,
        originalGrantId: path.grantId,
      };
      target.entries.push(entry);
      return reply(entry);
    }
    case 'M15': {
      const today = db.today();
      const from = q.from ?? today.slice(0, 8) + '01',
        to = q.to ?? nextDay(today);
      const inside = d => d >= from && d < to;
      const learners = db.users.filter(
        u => u.session.nextStep === 'Learn' && u.state === 'Active'
      );
      const done = learners
        .flatMap(u => u.attempts)
        .filter(
          a => a.view.attempt.state === 'Completed' && inside(a.completedOn)
        );
      const active = learners.filter(
        u =>
          u.entries.some(e => inside(e.studyDate)) ||
          u.attempts.some(a => inside(a.startedOn) || inside(a.completedOn))
      );
      const checkIns = learners
        .flatMap(u => u.entries)
        .filter(e => e.kind === 'CheckIn' && inside(e.studyDate)).length;
      return reply({
        pendingTeacherApplications: can('teacher.manage')
          ? db.applications.filter(a => a.state === 'Pending').length
          : null,
        pendingClassReviews: can('class.approve') ? pending.length : null,
        learning: can('analytics.read')
          ? {
              from,
              to,
              activeLearners: active.length,
              checkIns,
              completedSelfStudyLessons: done.filter(a => a.view.countsForStudy)
                .length,
              completedClassLessons: done.filter(a => a.view.enrollmentId)
                .length,
            }
          : null,
      });
    }
    case 'M16': {
      if (db.topics.some(t => t.slug === b.slug)) invalid();
      const topic = { ...b, topicId: db.id(), parentId: b.parentId ?? null };
      db.topics.push(topic);
      return reply(topic);
    }
    case 'M17': {
      const t = db.topics.find(x => x.topicId === path.topicId);
      if (!t) missing();
      let id = b.parentId;
      while (id) {
        if (id === t.topicId) bad();
        const p = db.topics.find(x => x.topicId === id);
        if (!p) missing();
        id = p.parentId;
      }
      return reply(Object.assign(t, b));
    }
    case 'M18': {
      const a = db.assets.get(path.assetId)?.asset;
      if (!a) missing();
      a.state = 'Blocked';
      return reply(a);
    }
    case 'M19':
      return reply(account(register(db, b, 'Teacher', true)));
    case 'M20':
    case 'M21': {
      if (!b.permissions.every(p => claims.Admin.includes(p))) deny();
      const g =
        id === 'M21'
          ? db.groups.find(g => g.groupId === path.groupId)
          : { groupId: db.id() };
      if (id === 'M21') requireStamp(g, stamp);
      else db.groups.push(g);
      update(g, pick(b, 'name permissions'));
      db.users
        .filter(u => u.groupIds.includes(g.groupId))
        .forEach(u => groups(db, u));
      return reply(g);
    }
    case 'M22':
      requireStamp(u?.session, stamp);
      if (
        u.session.accountKind !== 'Admin' ||
        b.groupIds.some(id => !db.groups.some(g => g.groupId === id))
      )
        bad();
      u.groupIds = b.groupIds;
      groups(db, u);
      return reply(account(u));
    case 'M25':
      return reply(db.settings);
    case 'M26':
      requireStamp(db.settings, stamp);
      if (b.minutesPerDayOptions.some((v, i, x) => i && x[i - 1] >= v)) bad();
      return reply(
        update(db.settings, { minutesPerDayOptions: b.minutesPerDayOptions })
      );
    case 'M27': {
      let raw;
      try {
        raw = await readXlsxFile(Buffer.from(await b.file.arrayBuffer()));
      } catch {
        bad();
      }
      const rows = raw
        .filter(
          r => r[1] && ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'].includes(r[4])
        )
        .map(r => ({
          rowId: db.id(),
          sourceLabel: String(r[1]),
          partOfSpeech: String(r[3]),
          level: r[4],
          wordId: r[1] === 'set' ? '51' : null,
          suggestedTopicIds: db.topics.slice(0, 1).map(t => t.topicId),
          topicIds: [],
          state: 'Pending',
          errors: [],
          stamp: uuid(),
        }));
      if (!rows.length) bad();
      const batch = {
        importId: db.id(),
        collection: b.collection,
        totalRows: rows.length,
        approvedRows: 0,
        state: 'Ready',
      };
      db.imports.push({ batch, rows });
      return reply(batch);
    }
    case 'M28':
    case 'M29': {
      const i = db.imports.find(i => i.batch.importId === path.importId);
      if (!i) missing();
      if (id === 'M28')
        return reply(
          page(
            i.rows.filter(r => !q.state || r.state === q.state),
            { batch: i.batch }
          )
        );
      const r = i.rows.find(x => x.rowId === path.rowId);
      requireStamp(r, stamp);
      if (
        b.decision === 'Approve' &&
        b.topicIds.some(id => !db.topics.some(t => t.topicId === id))
      )
        bad();
      update(
        r,
        b.decision === 'Reject'
          ? { state: 'Rejected' }
          : { state: 'Approved', ...pick(b, 'wordId level topicIds') }
      );
      i.batch.approvedRows = i.rows.filter(r => r.state === 'Approved').length;
      return reply(r);
    }
  }
}
