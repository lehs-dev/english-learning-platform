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
import { schedule, syncCalendar, periodRange } from './calendar.mjs';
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
  const entry = { ...template, lessonId, studyDate: db.today() };
  if (!user.fixture || user.entries.some(e => e.kind === kind))
    entry.eventId = db.id();
  user.entries.push(entry);
  if (kind === 'DailyPlan') user.day.dailyPlanAwarded = true;
  return entry;
}
export function daily(db, user, grants = []) {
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
  const today = db.today();
  if (
    b.kind === 'Complete' &&
    a.view.studyTaskId &&
    !user.tasks.some(
      t =>
        t.studyTaskId === a.view.studyTaskId &&
        !['Cancelled', 'Exempt'].includes(t.timing)
    )
  )
    fail(409, 'planning.task_replaced');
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
    if (
      (typeof key === 'number' && b.choiceNo == null) ||
      (typeof key !== 'number' && b.answerText == null)
    )
      fail(422, 'validation.failed');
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
    if (['Typing', 'Translation', 'Quiz'].includes(block.kind))
      fail(422, 'validation.failed');
    block.done = true;
    block.positionMs = b.positionMs ?? null;
  } else if (b.kind === 'Pause') r.state = 'Paused';
  else if (b.kind === 'Resume') r.state = 'Active';
  else if (b.kind === 'Abandon') r.state = 'Abandoned';
  else if (b.kind === 'Complete') {
    r.state = 'Completed';
    a.view.endedAt = now();
    a.completedOn = today;
    if (a.view.intent === 'Test')
      for (const x of a.view.blocks) x.isCorrect = a.scores[x.blockId] ?? null;
    if (a.view.countsForStudy && !a.view.enrollmentId) {
      const task = user.tasks.find(
        t =>
          t.lessonId === r.lessonId &&
          !t.completedAt &&
          !['Exempt', 'Cancelled'].includes(t.timing) &&
          (a.view.studyTaskId
            ? t.studyTaskId === a.view.studyTaskId
            : t.studyDate === today)
      );
      if (task) {
        update(task, {
          completedAttemptId: r.attemptId,
          completedAt: now(),
          completedOn: today,
          timing:
            task.studyDate === today
              ? 'OnTime'
              : task.studyDate > today
                ? 'Early'
                : 'Late',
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
  if (b.kind === 'Complete')
    Object.assign(r, { grants, xpAwarded: points(grants) });
  return { ...r, ...result, grants, xpAwarded: points(grants) };
}
function start({ membership, user, db, body: b, reply }) {
  const lesson = db.lessons.find(l => l.lessonId === b.lessonId);
  if (!lesson || lesson.hidden) missing();
  if (
    b.studyTaskId &&
    !user.tasks.some(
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
  let content =
    mode === 'Quiz' && lesson.module !== 'Video'
      ? lesson.blocks.filter(b => b.kind === 'Quiz')
      : lesson.blocks;
  if (b.retryOfId) {
    const previous = user.attempts.find(
      a => a.view.attempt.attemptId === b.retryOfId
    );
    if (
      !previous ||
      intent !== 'Practice' ||
      previous.view.attempt.state !== 'Completed' ||
      previous.view.mode !== mode ||
      previous.view.attempt.lessonId !== b.lessonId
    )
      invalid();
    content = previous.view.blocks.flatMap(x =>
      x.isCorrect === false
        ? [
            {
              ...x,
              done: false,
              choiceNo: null,
              answerText: null,
              solution: null,
              tryCount: 0,
              isCorrect: null,
              key: previous.keys[x.blockId],
            },
          ]
        : []
    );
    if (!content.length) invalid();
  }
  const old = user.attempts.find(
    a =>
      a.view.attempt.lessonId === b.lessonId &&
      a.view.mode === mode &&
      a.view.studyTaskId === (b.studyTaskId ?? null) &&
      a.view.retryOfId === (b.retryOfId ?? null) &&
      (!lesson.classId ||
        (a.view.attempt.versionId === lesson.versionId &&
          a.view.enrollmentId === membership.enrollmentId)) &&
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
    completionRule: mode === 'Read' ? 'Manual' : lesson.rule,
    countsForStudy: intent === 'Study' && mode !== 'Read' && !lesson.classId,
    enrollmentId: lesson.classId ? membership.enrollmentId : null,
  });
  const first = user.fixture && !user.attempts.length && b.lessonId === '42';
  Object.assign(view.attempt, {
    attemptId: first ? '501' : db.id(),
    versionId: lesson.versionId,
    lessonId: b.lessonId,
    canComplete: mode === 'Read' || lesson.rule === 'Manual',
    stamp: first ? view.attempt.stamp : uuid(),
  });
  view.blocks = content.map(({ key, unit, ...block }, index) => {
    const v = {
      ...view.blocks[0],
      textVi: null,
      ...block,
      blockId: first ? '201' : db.id(),
      sortNo: index + 1,
    };
    if (mode === 'Shadowing' && v.kind === 'Typing') v.kind = 'Sound';
    if (mode === 'Read') {
      v.kind = 'Text';
      v.required = false;
    } else if (['Typing', 'Translation'].includes(v.kind)) {
      keys[v.blockId] = key ?? (mode === 'EnVi' ? v.textVi : v.textEn);
      if (mode === 'EnVi') v.textVi = null;
      else v.textEn = null;
      if (mode === 'Dictation') v.textVi = null;
    } else if (key != null) keys[v.blockId] = key;
    return v;
  });
  user.attempts.unshift({
    startedOn: db.today(),
    view,
    keys,
    scores: {},
    perfect: true,
    updated: now(),
  });
  return reply(view.attempt, 201);
}
function planningOptions(db) {
  const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
  const targetsByLevel = {};
  for (const level of levels) {
    const targets = db.paths
      .filter(
        p =>
          p.kind === 'Level' &&
          p.state === 'Live' &&
          p.minLevel <= level &&
          p.maxLevel > level
      )
      .map(p => p.maxLevel);
    if (targets.length) targetsByLevel[level] = [...new Set(targets)].sort();
  }
  return { currentLevels: Object.keys(targetsByLevel), targetsByLevel };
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
  syncCalendar(db, user);
  const day = user.day,
    today = db.today();
  const options = {
    ...(user.fixture ? example('P12', 'options') : planningOptions(db)),
    minutesPerDayOptions: db.settings.minutesPerDayOptions,
  };
  const device = user.device;
  switch (id) {
    case 'P12':
      return reply(options);
    case 'P07': {
      if (!options.minutesPerDayOptions.includes(b.minutesPerDay))
        fail(422, 'planning.invalid_minutes');
      if (!options.targetsByLevel[b.currentLevel]?.includes(b.targetLevel))
        fail(422, 'planning.no_matching_path');
      if (day) requireStamp(day.upcomingPlan ?? day.plan, b.expectedStamp);
      const plan = schedule(db, user, b);
      if (!day) {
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
      if (b.expectedDate !== today) fail(409, 'day.changed');
      const grants = [];
      if (!day.checkInAwarded) {
        Object.assign(day, {
          checkedInAt:
            today === date
              ? example('P06').day.checkedInAt
              : today + 'T01:00:00Z',
          checkInAwarded: true,
          streakDays: day.streakDays + 1,
        });
        grants.push(grant(db, user, 'CheckIn'));
        daily(db, user, grants);
      }
      return reply({ day, grants, xpAwarded: points(grants) });
    }
    case 'P08': {
      const items = user.tasks.filter(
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
          asOf: today,
        })
      );
    }
    case 'P09':
      if (day.plan?.planId !== path.planId) missing();
      requireStamp(day.plan, b.expectedStamp);
      if (
        user.tasks.some(
          t => !t.completedAt && !['Cancelled', 'Exempt'].includes(t.timing)
        )
      )
        fail(422, 'learning.incomplete');
      return reply(update(day.plan, { state: 'Finished' }));
    case 'P10':
      return reply({
        ...summary(user),
        studyDate: q.date ?? today,
        entries: user.entries.filter(e => e.studyDate === (q.date ?? today)),
      });
    case 'P11': {
      const { from, to } = periodRange(today, q.period);
      const items = db.users
        .filter(
          u =>
            u.session.nextStep === 'Learn' &&
            u.state === 'Active' &&
            u.preferences?.inRanking !== false
        )
        .map(u => ({
          ...pick(u.session, 'displayName avatarUrl'),
          periodXp: u.entries
            .filter(e => e.studyDate >= from && e.studyDate < to)
            .reduce((n, e) => n + e.points, 0),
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
          from,
          to,
        })
      );
    }
    case 'L06':
    case 'L07': {
      if (id === 'L07') {
        if (
          !device ||
          device.until <= db.clock() ||
          session.transfer?.token !== b.transferToken ||
          session.transfer.lease !== device.leaseId
        )
          fail(409, 'learning.transfer_expired');
        delete session.transfer;
        db.emit(account, 'AccessChanged', null, null, null, device.sid);
      } else if (
        device &&
        device.sid !== session.id &&
        device.until > db.clock()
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
      user.device = { leaseId, sid: session.id, until: db.clock() + 120000 };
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
        if (
          enrollmentId &&
          !user.enrollments.some(
            e => e.enrollmentId === enrollmentId && e.state === 'Active'
          )
        )
          continue;
        if (
          q.module &&
          !db.lessons.some(
            l => l.lessonId === r.lessonId && l.module === q.module
          )
        )
          continue;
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
