import {
  uuid,
  now,
  example,
  update,
  requireStamp,
  missing,
  deny,
  fail,
  invalid,
  pick,
} from './contract.mjs';
import { match } from './catalog.mjs';
export const owner = (db, c) =>
  db.users.find(u => u.session.userId === c.teacherId);
const membership = (u, c) => u?.enrollments.find(e => e.classId === c?.classId);
const available = (db, c) =>
  ['Open', 'Closed'].includes(c?.effectiveState) &&
  owner(db, c)?.state === 'Active' &&
  owner(db, c)?.session.accountKind === 'Teacher';
export function setupClasses(db) {
  db.classes = [];
  db.comments = [];
  db.reviews = [];
  db.codes = new Map();
  db.applications = [];
  db.studio = db.lessons
    .filter(l => !l.classId)
    .map(l => ({
      ...pick(l, 'lessonId title module'),
      stamp: uuid(),
      classId: null,
      sortNo: null,
      sectionKey: null,
      draftVersionId: null,
      liveVersionId: l.versionId,
      visibility: 'Active',
    }));
  db.versions = db.lessons.map(l => ({
    version: {
      lessonId: l.lessonId,
      versionId: l.versionId,
      versionNo: 1,
      state: 'Live',
      stamp: uuid(),
      publishedAt: now(),
    },
    draft: {
      ...pick(l, 'title minutes cefr topicIds'),
      completionRule: l.rule,
      blocks: l.blocks.map(b => {
        const x = { kind: b.kind, required: b.required };
        for (const k of [
          'textEn',
          'textVi',
          'assetId',
          'senseId',
          'soundId',
          'markdown',
        ])
          if (b[k]) x[k] = b[k];
        if (b.kind === 'Typing' || b.kind === 'Translation') {
          x.unit = b.unit ?? 'Sentence';
          x.textEn ??= b.key;
        }
        if (b.kind === 'Quiz')
          x.choices = b.choices.map(y => ({
            label: y.label,
            isCorrect: y.choiceNo === b.key,
          }));
        return x;
      }),
    },
  }));
  for (const [i, joinMode] of ['Direct', 'Code', 'Approval'].entries()) {
    const c = create(
      db,
      db.users[0],
      {
        title: ['Giao tiếp cơ bản', 'Tiếng Anh công sở', 'Đọc hiểu nâng cao'][
          i
        ],
        description: 'Học cùng giảng viên qua tài liệu, video và câu hỏi.',
        topicId: '4',
        minLevel: 'A1',
        maxLevel: 'B1',
        joinMode,
      },
      ['12', '13', '14'][i]
    );
    c.effectiveState = c.gate = 'Open';
    if (i === 1) {
      db.codes.set(c.classId, 'ESTUDY');
      c.hasJoinCode = true;
    }
    for (const title of [
      'Chào hỏi',
      'Đặt câu hỏi',
      'Hỏi đường',
      'Ở quán cà phê',
    ]) {
      const l = {
        lessonId: db.id(),
        versionId: db.id(),
        classId: c.classId,
        title,
        rule: 'Manual',
        module: 'Class',
        availableModes: ['Standard'],
        defaultMode: 'Standard',
        blocks: [
          {
            kind: 'Document',
            markdown: example('T12', 'document', 0).blocks[0].markdown,
            required: false,
          },
          { kind: 'Video', assetId: '6002', required: false },
          {
            ...db.lessons.find(x => x.module === 'Grammar').blocks[0],
            required: false,
          },
        ],
      };
      db.lessons.push(l);
      db.versions.push({
        version: {
          versionId: l.versionId,
          lessonId: l.lessonId,
          versionNo: 1,
          state: 'Live',
          stamp: uuid(),
          publishedAt: now(),
        },
        draft: {
          ...example('T12', 'document', 0),
          title,
          blocks: [
            ...l.blocks.slice(0, 2),
            {
              kind: 'Quiz',
              textEn: l.blocks[2].textEn,
              required: false,
              choices: l.blocks[2].choices.map(x => ({
                label: x.label,
                isCorrect: x.choiceNo === 2,
              })),
            },
          ],
        },
      });
      db.studio.push({
        ...pick(l, 'lessonId classId title module'),
        draftVersionId: null,
        liveVersionId: l.versionId,
        stamp: uuid(),
        visibility: 'Active',
        sortNo: null,
        sectionKey: null,
      });
    }
  }
}
function create(db, u, b, classId = db.id()) {
  const c = {
    ...b,
    classId,
    teacherId: u.session.userId,
    teacherName: u.session.displayName,
    teacherAvatarUrl: null,
    topicName:
      db.topics.find(t => t.topicId === b.topicId)?.title ?? 'Tiếng Anh',
    learners: 0,
    lessons: 0,
    lectures: 0,
    videos: 0,
    questions: 0,
    gate: 'Closed',
    effectiveState: 'Draft',
    currentReview: null,
    hasJoinCode: false,
    stamp: uuid(),
    sections: [],
  };
  db.classes.push(c);
  return c;
}
function progress(db, c, u) {
  const e = membership(u, c);
  const attempts = u.attempts
    .filter(a => a.view.enrollmentId === e.enrollmentId)
    .sort((a, b) => b.updated.localeCompare(a.updated));
  const lessons = db.lessons
    .filter(
      l => l.classId === c.classId && !l.hidden && !db.blocked.has(l.versionId)
    )
    .map((l, i) => {
      const list = attempts.filter(a => a.view.attempt.lessonId === l.lessonId);
      const last = list[0],
        done = list.findLast(a => a.view.attempt.state === 'Completed');
      return {
        ...pick(l, 'lessonId title versionId'),
        sortNo: i + 1,
        sectionKey: null,
        sectionTitle: null,
        sectionSortNo: null,
        firstCompletedAt: done?.view.endedAt ?? null,
        lastAttemptId: last?.view.attempt.attemptId ?? null,
        lastVersionId: last?.view.attempt.versionId ?? null,
        completedVersionId: done?.view.attempt.versionId ?? null,
        lastOpenedVersionId: last?.view.attempt.versionId ?? null,
        hasNewVersion:
          !!done && !list.some(a => a.view.attempt.versionId === l.versionId),
        cursorNo: last?.view.attempt.cursorNo ?? null,
        lastActivityAt: last?.updated ?? null,
      };
    });
  const total = lessons.length,
    completed = lessons.filter(l => l.firstCompletedAt).length;
  return {
    classId: c.classId,
    enrollmentId: e.enrollmentId,
    total,
    completed,
    percent: total ? (100 * completed) / total : 0,
    latestLessonId: attempts[0]?.view.attempt.lessonId ?? null,
    lessons,
  };
}
export function guard(ctx) {
  const { id, user, path, db, body: b, account } = ctx;
  const a = user?.attempts.find(
    a => a.view.attempt.attemptId === path.attemptId
  );
  const l = db.lessons.find(
    l =>
      l.lessonId === (path.lessonId ?? a?.view.attempt.lessonId ?? b.lessonId)
  );
  const c = db.classes.find(c => c.classId === (path.classId ?? l?.classId));
  const e = membership(user, c);
  ctx.course = c;
  ctx.membership = e;
  if (id === 'L01' || ['L02', 'L03', 'L04'].includes(id)) {
    if (
      !l ||
      l.hidden ||
      db.blocked.has(a?.view.attempt.versionId ?? l.versionId)
    )
      missing();
    if (
      l.classId &&
      (!available(db, c) ||
        e?.state !== 'Active' ||
        (a && e.enrollmentId !== a.view.enrollmentId))
    )
      missing();
  }
  if (id === 'C08' && (!available(db, c) || e?.state !== 'Active')) missing();
  if (['C09', 'C10', 'C11', 'C12', 'C13'].includes(id)) {
    if (!c || !l || l.classId !== c.classId || l.hidden || !available(db, c))
      missing();
    if (
      e?.state !== 'Active' &&
      c.teacherId !== account &&
      !user.session.permissions.includes('comment.moderate.all')
    )
      deny();
  }
  if (['T05', 'T06', 'T07', 'T08', 'T09', 'T10', 'T20', 'T21'].includes(id)) {
    if (c?.teacherId !== account) deny();
    if (id !== 'T06' && !user.session.permissions.includes('class.manage.own'))
      deny();
  }
}
const publicCard = c =>
  pick(
    c,
    'classId title description topicName joinMode minLevel maxLevel teacherId teacherName teacherAvatarUrl learners lessons lectures videos questions'
  );
function roster(db, c) {
  return db.users
    .filter(u => membership(u, c)?.state === 'Active')
    .map(u => {
      const p = progress(db, c, u);
      return {
        ...pick(u.session, 'displayName avatarUrl'),
        learnerId: u.session.userId,
        completedLessons: p.completed,
        totalLessons: p.total,
        progressPct: p.percent,
        lastClassActivityAt:
          p.lessons
            .map(l => l.lastActivityAt)
            .filter(Boolean)
            .sort()
            .at(-1) ?? null,
        stamp: membership(u, c).stamp,
      };
    });
}
function teacher(db, u) {
  return {
    teacherId: u.session.userId,
    ...pick(u.session, 'displayName avatarUrl'),
    bio: u.bio ?? null,
    education: u.education ?? 'Giảng viên tiếng Anh',
    openClasses: db.classes.filter(
      c => c.teacherId === u.session.userId && c.effectiveState === 'Open'
    ).length,
  };
}
export function classes(ctx) {
  const {
    id,
    user,
    path,
    query: q,
    db,
    course: c,
    membership: e,
    body: b,
    reply,
    stamp,
    page,
    account,
  } = ctx;
  const teachers = db.users.filter(
    u => u.session.accountKind === 'Teacher' && u.state === 'Active'
  );
  const mine = db.classes.filter(x => x.teacherId === account);
  const app = db.applications.find(a => a.userId === account);
  for (const x of db.classes) {
    const ls = db.lessons.filter(l => l.classId === x.classId && !l.hidden);
    const author = owner(db, x)?.session;
    if (author) {
      x.teacherName = author.displayName;
      x.teacherAvatarUrl = author.avatarUrl;
    }
    x.lessons = ls.length;
    x.learners = roster(db, x).length;
    for (const [field, k] of [
      ['lectures', 'Document'],
      ['videos', 'Video'],
      ['questions', 'Quiz'],
    ])
      x[field] = ls.flatMap(l => l.blocks).filter(b => b.kind === k).length;
  }
  switch (id) {
    case 'C01':
      return reply(
        page(
          teachers
            .filter(
              t =>
                match(t.session.displayName, q.q) &&
                ((!q.cefr && !q.topicId) ||
                  db.classes.some(
                    x =>
                      x.teacherId === t.session.userId &&
                      available(db, x) &&
                      (!q.cefr ||
                        (x.minLevel <= q.cefr && q.cefr <= x.maxLevel)) &&
                      (!q.topicId || q.topicId === x.topicId)
                  ))
            )
            .map(t => teacher(db, t))
        )
      );
    case 'C02': {
      const u = teachers.find(u => u.session.userId === path.teacherId);
      if (!u) missing();
      return reply(teacher(db, u));
    }
    case 'C03':
      return reply(
        page(
          db.classes
            .filter(
              x =>
                available(db, x) &&
                match(x.title, q.q) &&
                (!q.teacherId || q.teacherId === x.teacherId) &&
                (!q.cefr || (x.minLevel <= q.cefr && q.cefr <= x.maxLevel)) &&
                (!q.topicId || x.topicId === q.topicId)
            )
            .map(publicCard)
        )
      );
    case 'C04':
      if (!available(db, c)) missing();
      return reply({
        ...publicCard(c),
        teacher: teacher(db, owner(db, c)),
        effectiveState: c.effectiveState,
        enrollment: e ?? null,
        allowedActions:
          e?.state === 'Active'
            ? ['Study', 'Leave']
            : c.gate === 'Open' &&
                !['Pending', 'Removed'].includes(e?.state) &&
                user?.session.permissions.includes('class.join')
              ? [
                  {
                    Direct: 'Enroll',
                    Code: 'EnterCode',
                    Approval: 'RequestJoin',
                  }[c.joinMode],
                ]
              : [],
      });
    case 'C05': {
      if (
        !available(db, c) ||
        c.gate !== 'Open' ||
        ['Active', 'Pending', 'Removed'].includes(e?.state)
      )
        invalid();
      if (
        c.joinMode === 'Code' &&
        (!b.code || db.codes.get(c.classId) !== b.code)
      )
        fail(422, 'class.invalid_join_code');
      const pending = c.joinMode === 'Approval';
      const enrollment = {
        classId: c.classId,
        enrollmentId: db.id(),
        learnerId: account,
        stamp: uuid(),
        joinedAt: pending ? null : now(),
        endedAt: null,
        state: pending ? 'Pending' : 'Active',
      };
      user.enrollments = user.enrollments.filter(x => x !== e);
      user.enrollments.push(enrollment);
      if (!pending) restore(user, enrollment);
      return reply(enrollment, pending ? 202 : 201);
    }
    case 'C06':
      return reply(
        page(user.enrollments.filter(e => !q.state || e.state === q.state))
      );
    case 'C07':
      if (e?.state !== 'Active' || e.enrollmentId !== b.enrollmentId)
        fail(409, 'class.enrollment_changed');
      requireStamp(e, stamp);
      user.attempts = user.attempts.filter(
        a => a.view.enrollmentId !== e.enrollmentId
      );
      return reply(update(e, { state: 'Left', endedAt: now() }));
    case 'C08':
      return reply(progress(db, c, user));
    case 'T01':
      return reply({ application: app ?? null });
    case 'T02': {
      if (app) {
        if (app.state !== 'Rejected') invalid();
        requireStamp(app, stamp);
      } else if (stamp !== null) invalid();
      if (
        !b.credentialAssetIds.length ||
        b.credentialAssetIds.some(id => {
          const a = db.assets.get(id);
          return (
            a?.owner !== account ||
            a.asset.purpose !== 'Credential' ||
            a.asset.state !== 'Ready'
          );
        })
      )
        fail(422, 'studio.invalid_asset');
      const x = update(app ?? {}, {
        ...pick(user.session, 'displayName userId avatarUrl'),
        ...pick(b, 'education bio credentialAssetIds'),
        state: 'Pending',
        reason: null,
        decidedAt: null,
      });
      if (!app) db.applications.push(x);
      return reply(x, app ? 200 : 201);
    }
    case 'T03':
      return reply(
        page(
          mine.filter(
            x =>
              match(x.title, q.q) && (!q.state || x.effectiveState === q.state)
          )
        )
      );
    case 'T04':
      return reply(create(db, user, b));
    case 'T05': {
      const { expectedStamp, ...patch } = b;
      requireStamp(c, stamp);
      return reply(update(c, patch));
    }
    case 'T06': {
      requireStamp(c, stamp);
      if (!['Draft', 'Returned'].includes(c.effectiveState)) invalid();
      if (c.currentReview) c.currentReview.isCurrent = false;
      const round = {
        classId: c.classId,
        reviewId: db.id(),
        roundNo: (c.currentReview?.roundNo ?? 0) + 1,
        isCurrent: true,
        outcome: 'Pending',
        reason: null,
        submittedAt: now(),
        decidedAt: null,
        stamp: uuid(),
      };
      db.reviews.unshift(round);
      update(c, { currentReview: round, effectiveState: 'Pending' });
      return reply(round);
    }
    case 'T07':
      requireStamp(c, stamp);
      if (
        !available(db, c) ||
        (b.gate === 'Open' && c.joinMode === 'Code' && !c.hasJoinCode)
      )
        invalid();
      return reply(update(c, { effectiveState: b.gate, gate: b.gate }));
    case 'T08': {
      const section = { ...b, classId: c.classId, sectionKey: uuid() };
      c.sections.push(section);
      return reply(section);
    }
    case 'T09':
      return reply(page(roster(db, c).filter(m => match(m.displayName, q.q))));
    case 'T10': {
      const u = db.users.find(u => u.session.userId === path.learnerId);
      const m = membership(u, c);
      requireStamp(m, stamp);
      const state = {
        Pending: { Approve: 'Active', Reject: 'Rejected' },
        Active: { Remove: 'Removed' },
        Removed: { AllowRejoin: 'Rejected' },
      }[m.state]?.[b.action];
      if (!state) invalid();
      if (state === 'Active') {
        m.joinedAt = now();
        restore(u, m);
      }
      if (state === 'Removed') {
        u.removed ??= new Map();
        u.removed.set(c.classId, m.enrollmentId);
        m.endedAt = now();
        db.emit(m.learnerId, 'AccessChanged');
      }
      return reply(update(m, { state }));
    }
    case 'T18': {
      const unanswered = db.comments
        .filter(
          x =>
            (!q.classId || x.classId === q.classId) &&
            x.isQuestion &&
            x.state === 'Visible' &&
            mine.some(c => c.classId === x.classId) &&
            !db.comments.some(
              y => y.parentId === x.commentId && y.authorId === account
            )
        )
        .map(x => pick(x, 'classId lessonId commentId createdAt'));
      const ids = new Set();
      const classes = mine
        .filter(x => !q.classId || q.classId === x.classId)
        .map(x => {
          const rows = roster(db, x);
          rows.forEach(r => ids.add(r.learnerId));
          return {
            ...pick(x, 'classId title effectiveState'),
            learnerCount: rows.length,
            assignedLessons: x.lessons * rows.length,
            completedLessons: rows.reduce((s, r) => s + r.completedLessons, 0),
            progressPct: rows.length
              ? rows.reduce((s, r) => s + r.progressPct, 0) / rows.length
              : 0,
            unansweredCount: unanswered.filter(y => y.classId === x.classId)
              .length,
          };
        });
      return reply({
        classes,
        classCount: classes.length,
        learnerCount: ids.size,
        unansweredCount: unanswered.length,
        unanswered,
      });
    }
    case 'T20':
      return reply(
        page(
          db.users
            .filter(u => membership(u, c)?.state === 'Pending')
            .map(u => ({
              ...pick(u.session, 'displayName avatarUrl'),
              ...pick(membership(u, c), 'learnerId stamp'),
              requestedAt: now(),
            }))
        )
      );
    case 'T21':
      requireStamp(c, stamp);
      if (c.joinMode !== 'Code') invalid();
      db.codes.set(c.classId, uuid().slice(0, 8));
      update(c, { hasJoinCode: true });
      return reply({ code: db.codes.get(c.classId), stamp: c.stamp });
    default:
      return comments(ctx);
  }
}
function restore(user, e) {
  const previous = user.removed?.get(e.classId);
  if (!previous) return;
  for (const a of user.attempts.filter(
    a =>
      a.view.enrollmentId === previous && a.view.attempt.state === 'Completed'
  )) {
    a.view.enrollmentId = e.enrollmentId;
    a.view.attempt.attemptId = String(
      BigInt(a.view.attempt.attemptId) + 100000000n
    );
  }
  user.removed.delete(e.classId);
}
function comments({
  id,
  user,
  account,
  db,
  path,
  body: b,
  page,
  reply,
  stamp,
  course: c,
}) {
  const list = db.comments.filter(
    x => x.lessonId === path.lessonId && x.classId === path.classId
  );
  const can = k => user.session.permissions.includes(k);
  const mod =
    can('comment.moderate.all') ||
    (c.teacherId === account && can('comment.moderate.own'));
  function show({ lessonId, classId, ...x }) {
    return {
      ...x,
      allowedActions:
        x.state === 'Visible'
          ? [
              ...(can('comment.write') ? ['Reply'] : []),
              ...(x.authorId === account ? ['Edit', 'Delete'] : []),
              ...(mod ? ['Hide'] : []),
            ]
          : [],
    };
  }
  if (id === 'C09') return reply(page(list.map(show)));
  if (id === 'C10') {
    if (
      (b.parentId &&
        !list.some(x => x.commentId === b.parentId && x.state === 'Visible')) ||
      (b.isQuestion && (b.parentId || user.session.accountKind !== 'Learner'))
    )
      deny();
    const x = {
      ...path,
      commentId: db.id(),
      parentId: b.parentId ?? null,
      authorId: account,
      authorName: user.session.displayName,
      body: b.body,
      isQuestion: b.isQuestion ?? false,
      state: 'Visible',
      createdAt: now(),
      editedAt: null,
      stamp: uuid(),
    };
    db.comments.push(x);
    if (b.parentId)
      db.notify(
        list.find(v => v.commentId === b.parentId).authorId,
        'Reply',
        x.commentId,
        'Có phản hồi cho bình luận của bạn'
      );
    return reply(show(x));
  }
  const x = list.find(x => x.commentId === path.commentId);
  if (!x || x.state !== 'Visible') missing();
  if (id === 'C11' ? !mod : x.authorId !== account) deny();
  requireStamp(x, stamp, id === 'C13');
  if (id === 'C12') update(x, { body: b.body, editedAt: now() });
  else update(x, { state: id === 'C13' ? 'Deleted' : 'Hidden', body: null });
  return reply(id === 'C13' ? undefined : show(x));
}
