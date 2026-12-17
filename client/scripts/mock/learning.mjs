import {
  example,
  uuid,
  now,
  date,
  nextDay,
  pick,
  fail,
  deny,
  missing,
  invalid,
  requireStamp,
  update,
} from './contract.mjs';
import { claims } from './identity.mjs';

export function summary(user) {
  const totalXp = user.entries.reduce((n, e) => n + e.points, 0);
  const levelNo = 1 + Math.floor(totalXp / 200);
  return { totalXp, levelNo, label: 'Cấp ' + levelNo };
}
export function grant(db, user, kind, lessonId = null) {
  const template =
    kind === 'DueReview'
      ? example('V12', 'due').grants[0]
      : example('P10').entries.find(e => e.kind === kind);
  const entry = { ...template, lessonId };
  if (!user.fixture || user.entries.some(e => e.kind === kind))
    entry.eventId = db.id();
  user.entries.push(entry);
  if (kind === 'DailyPlan') user.day.dailyPlanAwarded = true;
  return entry;
}
function daily(db, user, grants) {
  const d = user.day,
    required = d.tasks.filter(t => !['Cancelled', 'Exempt'].includes(t.timing));
  if (
    d.checkInAwarded &&
    !d.dailyPlanAwarded &&
    required.length &&
    required.every(t => t.completedAt)
  )
    grants.push(grant(db, user, 'DailyPlan'));
}
const points = grants => grants.reduce((n, g) => n + g.points, 0);
const normalize = s => s.trim().toLowerCase().replaceAll('.', '');
function act(ctx, a) {
  const { body: b, user, db } = ctx;
  const r = a.view.attempt;
  requireStamp(r, b.expectedStamp);
  if (!['Active', 'Paused'].includes(r.state)) invalid();
  const block = a.view.blocks.find(v => v.blockId === b.blockId);
  if (b.blockId && !block) missing();
  if (b.kind === 'Complete' && !r.canComplete) fail(422, 'learning.incomplete');
  if (b.kind === 'Reveal' && a.view.intent === 'Test') deny();
  const grants = [];
  const result = { solution: null, feedback: null, isCorrect: null };
  if (block) r.cursorNo = block.sortNo;
  if (b.kind === 'Answer') {
    const key = a.keys[block.blockId];
    if (key == null) invalid();
    const correct =
      b.choiceNo != null
        ? key === b.choiceNo
        : (Array.isArray(key) ? key : [key]).some(x =>
            block.kind === 'Typing'
              ? normalize(x) === normalize(b.answerText)
              : x === b.answerText
          );
    if (!correct) a.perfect = false;
    block.done = true;
    block.tryCount++;
    block.answerText = b.answerText ?? null;
    block.choiceNo = b.choiceNo ?? null;
    a.scores[block.blockId] = correct;
    if (a.view.intent !== 'Test') {
      block.isCorrect = result.isCorrect = correct;
      if (!correct)
        block.solution = result.solution = String(
          Array.isArray(key) ? key[0] : key
        );
    }
  } else if (b.kind === 'Reveal') {
    a.perfect = false;
    block.solution = result.solution = String(a.keys[block.blockId]);
  } else if (b.kind === 'Hint')
    result.feedback = block.hint ?? 'Hãy thử đọc lại câu hỏi.';
  else if (b.kind === 'Progress') {
    block.done = true;
    block.positionMs = b.positionMs ?? null;
  } else if (b.kind === 'Pause') r.state = 'Paused';
  else if (b.kind === 'Resume') r.state = 'Active';
  else if (b.kind === 'Abandon') r.state = 'Abandoned';
  else if (b.kind === 'Complete') {
    r.state = 'Completed';
    a.view.endedAt = now();
    if (a.view.intent === 'Test')
      for (const x of a.view.blocks) x.isCorrect = a.scores[x.blockId] ?? null;
    if (a.view.countsForStudy && !a.view.enrollmentId) {
      const task = user.day.tasks.find(
        t =>
          t.lessonId === r.lessonId &&
          !t.completedAt &&
          !['Exempt', 'Cancelled'].includes(t.timing) &&
          (!a.view.studyTaskId || t.studyTaskId === a.view.studyTaskId)
      );
      if (task) {
        update(task, {
          completedAttemptId: r.attemptId,
          completedAt: now(),
          completedOn: date,
          timing: 'OnTime',
        });
        r.completedTaskId = task.studyTaskId;
      }
      if (
        !user.entries.some(
          e => e.kind === 'Lesson' && e.lessonId === r.lessonId
        )
      ) {
        grants.push(grant(db, user, 'Lesson', r.lessonId));
        if (a.perfect && Object.keys(a.scores).length)
          grants.push(grant(db, user, 'Perfect', r.lessonId));
      }
      daily(db, user, grants);
    }
  }
  const blocks = a.view.blocks;
  const all = items => items.length > 0 && items.every(x => x.done);
  const scores = Object.values(a.scores);
  r.canComplete =
    r.state === 'Active' &&
    (a.view.completionRule === 'Manual' ||
      (a.view.completionRule === 'CardsOrQuiz'
        ? all(blocks.filter(x => x.kind === 'Card')) ||
          all(blocks.filter(x => x.kind === 'Quiz'))
        : all(blocks.filter(x => x.required))));
  if (
    scores.length &&
    !a.view.enrollmentId &&
    (a.view.intent !== 'Test' || r.state === 'Completed')
  )
    r.scorePct = Math.round(
      (100 * scores.filter(Boolean).length) / scores.length
    );
  r.stamp =
    user.fixture &&
    r.attemptId === '501' &&
    b.kind === 'Answer' &&
    block.tryCount === 1
      ? 'answer-2'
      : user.fixture && r.attemptId === '501' && b.kind === 'Complete'
        ? 'completed-3'
        : uuid();
  a.updated = now();
  return { ...r, ...result, grants, xpAwarded: points(grants) };
}
function start({ user, db, body: b, reply }) {
  const lesson = db.lessons.find(l => l.lessonId === b.lessonId);
  if (!lesson) missing();
  if (
    b.studyTaskId &&
    !user.day.tasks.some(
      t =>
        t.studyTaskId === b.studyTaskId &&
        t.lessonId === b.lessonId &&
        !t.completedAt &&
        !['Cancelled', 'Exempt'].includes(t.timing)
    )
  )
    fail(422, 'planning.invalid_task');
  const mode = !b.mode || b.mode === 'Standard' ? lesson.defaultMode : b.mode;
  if (!lesson.availableModes.includes(mode)) fail(422, 'learning.invalid_mode');
  const intent = b.intent ?? 'Study';
  const old = user.attempts.find(
    a =>
      a.view.attempt.lessonId === b.lessonId &&
      a.view.mode === mode &&
      a.view.intent === intent &&
      ['Active', 'Paused'].includes(a.view.attempt.state)
  );
  if (old && !b.restart) return reply(old.view.attempt, 200);
  if (old) {
    requireStamp(old.view.attempt, b.expectedStamp);
    old.view.attempt.state = 'Abandoned';
  }
  const view = example('L02');
  const keys = {};
  Object.assign(view, {
    mode,
    intent,
    retryOfId: b.retryOfId ?? null,
    studyTaskId: b.studyTaskId ?? null,
    title: lesson.title,
    completionRule: lesson.rule,
    countsForStudy: intent === 'Study' && mode !== 'Read' && !lesson.classId,
    enrollmentId: lesson.enrollmentId ?? null,
  });
  const first = user.fixture && !user.attempts.length && b.lessonId === '42';
  Object.assign(view.attempt, {
    attemptId: first ? '501' : db.id(),
    versionId: lesson.versionId,
    lessonId: b.lessonId,
    canComplete: lesson.rule === 'Manual',
    stamp: first ? view.attempt.stamp : uuid(),
  });
  view.blocks = lesson.blocks.map(({ key, ...block }, index) => {
    const v = {
      ...view.blocks[0],
      textVi: null,
      ...block,
      blockId: first ? '201' : db.id(),
      sortNo: index + 1,
    };
    if (mode === 'Read') {
      v.kind = 'Text';
      v.required = false;
    } else if (['Typing', 'Translation'].includes(v.kind)) {
      keys[v.blockId] = key ?? (mode === 'EnVi' ? v.textVi : v.textEn);
      if (mode === 'EnVi') v.textVi = null;
      else v.textEn = null;
    } else if (key != null) keys[v.blockId] = key;
    return v;
  });
  user.attempts.unshift({
    view,
    keys,
    scores: {},
    perfect: true,
    updated: now(),
  });
  return reply(view.attempt, 201);
}
export function learning(ctx) {
  const {
    id,
    user,
    db,
    session,
    body: b,
    reply,
    path,
    query: q,
    page,
    account,
  } = ctx;
  const day = user.day;
  const options = {
    ...example('P12', 'options'),
    minutesPerDayOptions: db.settings.minutesPerDayOptions,
  };
  const device = user.device;
  switch (id) {
    case 'P04':
      return reply(
        page(
          db.lessons
            .filter(l => !l.classId)
            .map(l =>
              pick(
                l,
                'lessonId title module cefr minutes topicIds availableModes defaultMode'
              )
            )
        )
      );
    case 'P12':
      return reply(options);
    case 'P07': {
      if (!options.minutesPerDayOptions.includes(b.minutesPerDay))
        fail(422, 'planning.invalid_minutes');
      if (!options.targetsByLevel[b.currentLevel]?.includes(b.targetLevel))
        fail(422, 'planning.no_matching_path');
      if (day) requireStamp(day.upcomingPlan ?? day.plan, b.expectedStamp);
      const plan = {
        ...example('P07', 'firstLesson', 201),
        goalLevel: b.targetLevel,
        dailyMinutes: b.minutesPerDay,
      };
      if (day) {
        day.upcomingPlan = Object.assign(plan, {
          state: 'Scheduled',
          planId: db.id(),
          startsOn: nextDay(date),
          estimatedEndDate: nextDay(date),
          stamp: uuid(),
        });
      } else {
        user.day = { ...example('P05'), plan };
        Object.assign(user.session, {
          nextStep: 'Learn',
          onboardingRequired: false,
          permissions: user.fixture
            ? example('A04').permissions
            : claims.Learner,
          stamp: example('A04').stamp,
        });
      }
      user.preferences = {
        ...user.preferences,
        ...pick(b, 'currentLevel targetLevel minutesPerDay'),
        accent: user.preferences?.accent ?? 'US',
        utcOffset: '+07:00',
        inRanking: user.preferences?.inRanking ?? true,
        allowFriendRequests: user.preferences?.allowFriendRequests ?? true,
        onboardedAt: now(),
        stamp: uuid(),
      };
      return reply(plan);
    }
    case 'P05':
      return reply(day);
    case 'P06': {
      if (b.expectedDate !== date) fail(409, 'day.changed');
      const grants = [];
      if (!day.checkInAwarded) {
        Object.assign(
          day,
          pick(example('P06').day, 'checkedInAt checkInAwarded streakDays')
        );
        grants.push(grant(db, user, 'CheckIn'));
        daily(db, user, grants);
      }
      return reply({ day, grants, xpAwarded: points(grants) });
    }
    case 'P08': {
      const items = day.tasks.filter(
        t =>
          (!q.filter || t.timing === q.filter) &&
          (!q.from || q.from <= t.studyDate) &&
          (!q.to || t.studyDate < q.to) &&
          (!q.planId || q.planId === t.planId)
      );
      const active = items.filter(
        t => !['Cancelled', 'Exempt'].includes(t.timing)
      );
      const completed = active.filter(t => t.completedAt).length;
      return reply(
        page(items, {
          completed,
          total: active.length,
          percent: active.length ? (100 * completed) / active.length : 0,
          asOf: date,
        })
      );
    }
    case 'P09':
      if (day.plan?.planId !== path.planId) missing();
      requireStamp(day.plan, b.expectedStamp);
      if (
        day.tasks.some(
          t => !t.completedAt && !['Cancelled', 'Exempt'].includes(t.timing)
        )
      )
        fail(422, 'learning.incomplete');
      return reply(update(day.plan, { state: 'Finished' }));
    case 'P10':
      return reply({
        ...summary(user),
        studyDate: q.date ?? date,
        entries: user.entries.filter(e => e.studyDate === (q.date ?? date)),
      });
    case 'P11': {
      const items = db.users
        .filter(
          u =>
            u.session.nextStep === 'Learn' &&
            u.state === 'Active' &&
            u.preferences?.inRanking !== false
        )
        .map(u => ({
          ...pick(u.session, 'displayName avatarUrl'),
          periodXp: summary(u).totalXp,
          levelNo: summary(u).levelNo,
          isMe: u === user,
        }))
        .sort((a, b) => b.periodXp - a.periodXp);
      items.forEach(
        item =>
          (item.rank = items.findIndex(i => i.periodXp === item.periodXp) + 1)
      );
      return reply(
        page(items, {
          period: q.period,
          from: q.period === 'Week' ? '2026-12-14' : '2026-12-01',
          to: q.period === 'Week' ? '2026-12-21' : '2027-01-01',
        })
      );
    }
    case 'L06':
    case 'L07': {
      if (id === 'L07') {
        if (
          !device ||
          device.until <= Date.now() ||
          session.transfer?.token !== b.transferToken ||
          session.transfer.lease !== device.leaseId
        )
          fail(409, 'learning.transfer_expired');
        delete session.transfer;
        db.emit(account, 'AccessChanged', null, null, null, device.sid);
      } else if (
        device &&
        device.sid !== session.id &&
        device.until > Date.now()
      ) {
        session.transfer = { token: uuid(), lease: device.leaseId };
        fail(409, 'learning.device_in_use', {
          transferToken: session.transfer.token,
        });
      }
      const leaseId =
        device?.sid === session.id
          ? device.leaseId
          : !device && user.fixture
            ? example('L06').leaseId
            : uuid();
      user.device = { leaseId, sid: session.id, until: Date.now() + 120000 };
      return reply({
        leaseId,
        expiresAt:
          !device && user.fixture
            ? example('L06').expiresAt
            : new Date(user.device.until).toISOString(),
      });
    }
    case 'L08':
      if (device?.sid !== session.id || device.leaseId !== b.leaseId) invalid();
      delete user.device;
      return reply();
    case 'L01':
      return start(ctx);
    case 'L02':
    case 'L03': {
      const a = user.attempts.find(
        a => a.view.attempt.attemptId === path.attemptId
      );
      if (!a) missing();
      return reply(id === 'L02' ? a.view : act(ctx, a));
    }
    case 'L05': {
      const items = new Map();
      for (const a of user.attempts) {
        const { attempt: r, enrollmentId, endedAt } = a.view;
        if (q.lessonId && q.lessonId !== r.lessonId) continue;
        if (!items.has(r.lessonId))
          items.set(r.lessonId, {
            lessonId: r.lessonId,
            enrollmentId,
            lastAttemptId: r.attemptId,
            lastActivityAt: a.updated,
            firstCompletedAt: null,
            bestScore: null,
          });
        const item = items.get(r.lessonId);
        if (endedAt) item.firstCompletedAt = endedAt;
        if (r.scorePct != null)
          item.bestScore = Math.max(r.scorePct, item.bestScore ?? 0);
      }
      return reply(page([...items.values()]));
    }
    default:
      missing();
  }
}
