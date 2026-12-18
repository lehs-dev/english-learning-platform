import { Assessment } from './Assessment';
import { modules, artFor } from './lessonLabels';
import { SkillArt } from '../../shared/ui/SkillArt';
import { useState } from 'react';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { useAccount } from '../../shared/api/session';
import { Remote, Status, List } from '../../shared/ui/Remote';
import type { Schema } from '../../shared/api/v2';
const names = {
  CheckIn: 'Điểm danh',
  Lesson: 'Bài học',
  DailyPlan: 'Hoàn tất lịch',
  Perfect: 'Hoàn hảo',
  DueReview: 'Ôn đúng hạn',
  Reversal: 'Điều chỉnh',
};
export function Xp() {
  const [date, set] = useState('');
  const data = useQuery('getXp', { query: { date: date || undefined } });
  return (
    <section className="sheet">
      <h2>Điểm kinh nghiệm</h2>
      <Remote data={data}>
        {s => (
          <>
            <h1>
              {s.totalXp} XP · {s.label}
            </h1>
            <label>
              Ngày nhận điểm
              <input
                type="date"
                value={date || s.studyDate}
                onChange={e => set(e.target.value)}
              />
            </label>
            {s.entries.length ? (
              s.entries.map(g => (
                <p
                  className="bar"
                  key={g.eventId}
                >
                  {names[g.kind]}
                  <b>
                    {g.points > 0 ? '+' : ''}
                    {g.points} XP
                  </b>
                </p>
              ))
            ) : (
              <p>Ngày này chưa có điểm.</p>
            )}
          </>
        )}
      </Remote>
    </section>
  );
}
const timing = {
  Today: 'Hôm nay',
  Early: 'Đã học trước',
  Overdue: 'Học bù',
  Upcoming: 'Học trước',
  OnTime: 'Đã xong',
  Late: 'Đã học bù',
  Cancelled: 'Đã thay',
  Exempt: 'Được miễn',
};
export function nextTask(tasks: Schema['Task'][] = []) {
  return tasks
    .filter(
      t => !t.completedAttemptId && !['Cancelled', 'Exempt'].includes(t.timing)
    )
    .sort((a, b) => a.sortNo - b.sortNo)[0];
}
export function taskLink(t: Schema['Task'], lesson?: Schema['LessonCard']) {
  return (
    '#/study/' +
    t.lessonId +
    '?task=' +
    t.studyTaskId +
    (lesson ? '&mode=' + lesson.defaultMode : '')
  );
}
export function Task({
  task: t,
  next = false,
  lesson,
}: {
  task: Schema['Task'];
  next?: boolean;
  lesson?: Schema['LessonCard'];
}) {
  const { can } = useAccount();
  return (
    <article
      className="task-line slip"
      data-next={next}
    >
      <SkillArt
        kind={
          t.completedAttemptId
            ? 'Progress'
            : lesson
              ? artFor(lesson.module)
              : 'Grammar'
        }
      />
      <div>
        <small>
          {next && <strong>Tiếp theo · </strong>}
          {lesson
            ? modules[lesson.module]
            : t.studyDate + ' · ' + timing[t.timing]}{' '}
          {t.replacesTaskId && '· Bài thay thế'}
        </small>
        <h2>{t.title}</h2>
      </div>
      <small>{t.budgetMinutes} phút</small>
      {t.completedAttemptId ? (
        <a href={'#/attempt/' + t.completedAttemptId}>✓ Xem lại</a>
      ) : (
        can('study.learn') &&
        !['Cancelled', 'Exempt'].includes(t.timing) && (
          <div className="bar">
            <a
              className="action primary"
              href={taskLink(t, lesson)}
            >
              Học ngay →
            </a>
            {lesson?.module === 'Typing' && (
              <a href={taskLink(t, lesson) + '&intent=Test'}>Tự kiểm tra</a>
            )}
          </div>
        )
      )}
    </article>
  );
}
export function Schedule() {
  const [filter, set] = useState<Schema['TaskFilter']>(),
    job = useCommand();
  const day = useQuery('getDay', {}),
    plan = day.value?.upcomingPlan ?? day.value?.plan;
  const summary = useQuery(
    'listTasks',
    plan && ['Active', 'Scheduled'].includes(plan.state)
      ? { query: { planId: plan.planId, limit: 1 } }
      : null
  );
  return (
    <section className="sheet">
      <div className="bar">
        <h1>Lịch học</h1>
        <a href="#/goals">Đổi mục tiêu</a>
      </div>
      {import.meta.env.MODE !== 'mock' && plan?.state === 'Finished' && (
        <Assessment />
      )}
      {plan && ['Active', 'Scheduled'].includes(plan.state) && (
        <Remote data={summary}>
          {s =>
            s.completed === s.total ? (
              <div className="paper mint">
                <h2>
                  {s.total
                    ? 'Đã học hết bài trong chặng này'
                    : 'Chặng này không còn bài bắt buộc'}
                </h2>
                <p>
                  {s.total
                    ? 'Bạn có thể xem tổng kết và chọn mục tiêu tiếp theo.'
                    : 'Các bài được miễn không tính vào tiến độ và không phát XP bài học.'}
                </p>
                <button
                  disabled={job.busy}
                  onClick={() =>
                    job.run(
                      'finishPlan',
                      {
                        path: { planId: plan.planId },
                        body: { expectedStamp: plan.stamp },
                      },
                      () => {
                        day.reload();
                        job.notify('Đã kết thúc lộ trình.');
                      },
                      () => {
                        day.reload();
                        summary.reload();
                        return false;
                      }
                    )
                  }
                >
                  Xác nhận kết thúc lộ trình
                </button>
              </div>
            ) : null
          }
        </Remote>
      )}
      <select
        aria-label="Thời gian"
        value={filter ?? ''}
        onChange={e =>
          set((e.target.value as Schema['TaskFilter']) || undefined)
        }
      >
        <option value="">Tất cả</option>
        {(['Overdue', 'Today', 'Upcoming', 'Early', 'Exempt'] as const).map(
          k => (
            <option
              key={k}
              value={k}
            >
              {timing[k]}
            </option>
          )
        )}
      </select>
      <List
        id="listTasks"
        input={{ query: { filter } }}
        header={s => (
          <>
            <p>
              {s.total
                ? s.completed + '/' + s.total + ' bài · ' + s.percent + '%'
                : 'Không có bài bắt buộc trong danh sách này.'}
            </p>
          </>
        )}
        render={t => (
          <Task
            key={t.studyTaskId}
            task={t}
          />
        )}
      />
      <Status job={job} />
    </section>
  );
}
