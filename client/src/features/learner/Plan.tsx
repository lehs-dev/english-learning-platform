import { useState } from 'react';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { useAccount } from '../../shared/api/session';
import { Remote, Status, List } from '../../shared/ui/Remote';
import type { Schema } from '../../shared/api/v2';
import { SkillArt } from '../../shared/ui/SkillArt';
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
function Task({ task: t }: { task: Schema['Task'] }) {
  const { can } = useAccount();
  return (
    <article className="bar">
      <div>
        <small>
          {t.studyDate} · {timing[t.timing]}{' '}
          {t.replacesTaskId && '· Bài thay thế'}
        </small>
        <h2>{t.title}</h2>
        <p>{t.budgetMinutes} phút</p>
      </div>
      {t.completedAttemptId ? (
        <a href={'#/attempt/' + t.completedAttemptId}>✓ Xem lại</a>
      ) : (
        can('study.learn') &&
        !['Cancelled', 'Exempt'].includes(t.timing) && (
          <a
            className="action primary"
            href={'#/study/' + t.lessonId + '?task=' + t.studyTaskId}
          >
            Học ngay →
          </a>
        )
      )}
    </article>
  );
}
export function Schedule() {
  const [filter, set] = useState<Schema['TaskFilter']>(),
    job = useCommand();
  const day = useQuery('getDay', {}),
    plan = day.value?.plan;
  return (
    <section className="sheet">
      <div className="bar">
        <h1>Lịch học</h1>
        <a href="#/goals">Đổi mục tiêu</a>
      </div>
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
              {s.completed}/{s.total} bài · {s.percent}%
            </p>
            {plan &&
              plan.state === 'Active' &&
              !filter &&
              s.percent === 100 && (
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
                      }
                    )
                  }
                >
                  Xác nhận kết thúc lộ trình
                </button>
              )}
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
export function Today() {
  const { user } = useAccount();
  const day = useQuery('getDay', {}),
    job = useCommand();
  return (
    <Remote data={day}>
      {d => (
        <>
          <section className="hero bar">
            <div>
              <small>
                {d.studyDate} · UTC{d.utcOffset}
              </small>
              <h1>Chào {user?.displayName}!</h1>
              <p>
                Chuỗi {d.streakDays} ngày ·{' '}
                {d.plan?.state === 'Finished'
                  ? 'Đã hoàn tất lộ trình'
                  : d.plan
                    ? d.plan.startLevel +
                      ' → ' +
                      d.plan.goalLevel +
                      ' · ' +
                      d.plan.totalMinutes +
                      ' phút trong ' +
                      d.plan.scheduledDays +
                      ' ngày'
                    : 'Tự học tự do'}
              </p>
              {d.upcomingPlan && (
                <p>
                  Mục tiêu mới {d.upcomingPlan.goalLevel} từ{' '}
                  {d.upcomingPlan.startsOn}
                </p>
              )}
              <button
                disabled={!!d.checkedInAt || job.busy}
                onClick={() =>
                  job.run(
                    'checkIn',
                    { body: { expectedDate: d.studyDate } },
                    r => {
                      job.notify('Đã điểm danh · +' + r.xpAwarded + ' XP');
                      day.reload();
                    },
                    e => {
                      if (e.code === 'day.changed') day.reload();
                      return false;
                    }
                  )
                }
              >
                {d.checkedInAt ? '✓ Đã điểm danh' : 'Điểm danh'}
              </button>
              <Status job={job} />
            </div>
            <SkillArt kind="Reading" />
          </section>
          <div className="split">
            <section className="sheet">
              <div className="bar">
                <h2>Bài học hôm nay</h2>
                <a href="#/schedule">Xem lịch →</a>
              </div>
              {d.tasks.length ? (
                d.tasks.map(t => (
                  <Task
                    key={t.studyTaskId}
                    task={t}
                  />
                ))
              ) : (
                <p>
                  Hôm nay không có bài theo lịch.{' '}
                  <a href="#/lessons">Khám phá bài học</a>
                </p>
              )}
              {d.plan?.state === 'Finished' && (
                <a href="#/goals">Chọn mục tiêu tiếp theo</a>
              )}
            </section>
            <Xp key={d.checkedInAt} />
          </div>
        </>
      )}
    </Remote>
  );
}
