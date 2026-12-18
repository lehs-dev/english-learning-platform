import { date, example, uuid, nextDay, update, fail } from './contract.mjs';
const active = t => !['Exempt', 'Cancelled'].includes(t.timing);
export function syncCalendar(db, u) {
  const d = u?.day;
  if (!d) return;
  u.tasks ??= d.tasks;
  const today = db.today();
  if (d.studyDate !== today) {
    const yesterday = d.studyDate === nextDay(today, -1);
    if (!yesterday || !d.checkInAwarded) d.streakDays = 0;
    Object.assign(d, {
      studyDate: today,
      checkedInAt: null,
      checkInAwarded: false,
      dailyPlanAwarded: false,
    });
    if (d.upcomingPlan?.startsOn <= today) {
      d.plan = update(d.upcomingPlan, { state: 'Active' });
      d.upcomingPlan = null;
    }
  }
  for (const task of u.tasks)
    if (active(task) && !task.completedAt)
      task.timing =
        task.studyDate === today
          ? 'Today'
          : task.studyDate < today
            ? 'Overdue'
            : 'Upcoming';
  d.tasks = u.tasks.filter(
    t => t.studyDate === today && t.timing !== 'Cancelled'
  );
}
export function schedule(db, u, b) {
  const today = db.today(),
    startsOn = u.day ? nextDay(today) : today;
  const path = db.paths.findLast(
    p =>
      p.kind === 'Level' &&
      (p.pathId !== '24' || u.fixture) &&
      p.state === 'Live' &&
      p.maxLevel === b.targetLevel &&
      p.minLevel <= b.currentLevel
  );
  if (!path) fail(422, 'planning.no_matching_path');
  const previous = u.tasks ?? [],
    keep = previous.filter(t => t.studyDate <= today || t.completedAt);
  const lessons = path.lessonIds
    .map(id =>
      db.lessons.find(
        l =>
          l.lessonId === id &&
          !l.classId &&
          !l.hidden &&
          !db.blocked.has(l.versionId)
      )
    )
    .filter(
      l =>
        l &&
        l.cefr > b.currentLevel &&
        l.cefr <= b.targetLevel &&
        !keep.some(t => t.lessonId === l.lessonId && active(t))
    );
  const template = example('P05');
  const fixture = u.fixture && !u.day && path.pathId === '24' && today === date;
  const plan = {
    ...template.plan,
    startLevel: b.currentLevel,
    goalLevel: b.targetLevel,
    startsOn,
    dailyMinutes: b.minutesPerDay,
    pathId: path.pathId,
    state: u.day ? 'Scheduled' : 'Active',
    totalMinutes: 0,
    scheduledDays: 0,
    estimatedEndDate: startsOn,
  };
  if (!fixture) Object.assign(plan, { planId: db.id(), stamp: uuid() });
  let used = 0;
  const tasks = [];
  for (const l of lessons) {
    if (!tasks.length || used + l.minutes > b.minutesPerDay) {
      plan.scheduledDays++;
      plan.estimatedEndDate = nextDay(startsOn, plan.scheduledDays - 1);
      used = 0;
    }
    used += l.minutes;
    plan.totalMinutes += l.minutes;
    tasks.push({
      ...template.tasks[0],
      studyTaskId: fixture ? '801' : db.id(),
      planId: plan.planId,
      lessonId: l.lessonId,
      title: l.title,
      studyDate: plan.estimatedEndDate,
      budgetMinutes: l.minutes,
      sortNo: tasks.length + 1,
    });
  }
  if (!tasks.length) fail(422, 'planning.no_matching_path');
  u.tasks = [...keep, ...tasks];
  if (u.day) u.day.upcomingPlan = plan;
  else u.day = { ...template, plan };
  syncCalendar(db, u);
  return plan;
}
export function withdraw(db, u, lesson) {
  if (!u.day || !lesson || lesson.classId) return;
  syncCalendar(db, u);
  for (const t of u.tasks) {
    if (t.lessonId !== lesson.lessonId || t.completedAt || !active(t)) continue;
    const alternatives = db.lessons.filter(
      l =>
        l.lessonId !== lesson.lessonId &&
        !l.classId &&
        !l.hidden &&
        !db.blocked.has(l.versionId) &&
        l.cefr === lesson.cefr &&
        l.module === lesson.module &&
        l.topicIds.some(x => lesson.topicIds.includes(x)) &&
        !u.tasks.some(
          row =>
            active(row) &&
            row.lessonId === l.lessonId &&
            row.studyDate === t.studyDate
        )
    );
    const replacement = alternatives.sort(
      (a, b) =>
        Math.abs(t.budgetMinutes - a.minutes) -
        Math.abs(t.budgetMinutes - b.minutes)
    )[0];
    if (replacement) {
      u.tasks.push({
        ...t,
        lessonId: replacement.lessonId,
        title: replacement.title,
        studyTaskId: db.id(),
        replacesTaskId: t.studyTaskId,
        budgetMinutes: replacement.minutes,
        stamp: uuid(),
      });
      update(t, { timing: 'Cancelled' });
    } else update(t, { timing: 'Exempt' });
  }
  syncCalendar(db, u);
}
export function periodRange(today, period) {
  if (period === 'Week') {
    const from = nextDay(today, -((new Date(today).getUTCDay() + 6) % 7));
    return { from, to: nextDay(from, 7) };
  }
  const from = today.slice(0, 8) + '01';
  return { from, to: nextDay(from, 32).slice(0, 8) + '01' };
}
