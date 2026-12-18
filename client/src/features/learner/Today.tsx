import { Suggestions } from './Suggestions';
import { useAccount } from '../../shared/api/session';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { Remote, Status } from '../../shared/ui/Remote';
import { SkillArt } from '../../shared/ui/SkillArt';
import { skills, useSummaryData, type Skill } from './Notebook';
import { Task, nextTask } from './Plan';
import type { Schema } from '../../shared/api/v2';

const tiles: Skill[] = [
  'typing',
  'vocabulary',
  'grammar',
  'dictionary',
  'sounds',
  'reading',
  'videos',
  'paths',
];
const weekdays = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];

function Greeting({ d }: { d: Schema['Day'] }) {
  const { user } = useAccount(),
    { day, xp } = useSummaryData()!,
    job = useCommand();
  const date = new Date(d.studyDate + 'T00:00Z'),
    index = (date.getUTCDay() + 6) % 7;
  return (
    <section className="paper ribbon greeting">
      <h1>
        Chào {user?.displayName}, học tiếp nhé.
        <img
          className="study-owl"
          alt=""
          src="/owl-estudy.svg"
        />
      </h1>
      <div className="attendance">
        <time dateTime={d.studyDate}>
          <small>Tháng {date.getUTCMonth() + 1}</small>
          <b>{date.getUTCDate()}</b> {index === 6 ? 'CN' : 'Thứ ' + (index + 2)}
        </time>
        <div className="check-strip">
          <span className="book-streak">
            <svg
              viewBox="0 0 32 38"
              aria-hidden="true"
              className={d.checkedInAt ? 'lit' : ''}
            >
              <path
                fill="currentColor"
                d="M15 1C18 10 5 12 8 21Q4 19 4 15C-4 30 8 37 16 37S34 29 29 17Q28 22 25 22C27 13 21 4 15 1Z"
              />
              <path
                fill="#ffd677"
                d="M17 16C16 23 9 24 10 30C11 37 22 37 23 30Q24 26 17 16Z"
              />
            </svg>
            <b>{d.streakDays ? d.streakDays + ' ngày' : 'Chuỗi mới'}</b>
            <small>Chuỗi điểm danh</small>
          </span>
          <div className="book-week">
            {weekdays.map((label, i) => (
              <span
                key={label}
                aria-current={i === index ? 'date' : undefined}
              >
                {label}
                <b>
                  {i === index && d.checkedInAt ? '✓' : i === index ? '○' : '·'}
                </b>
              </span>
            ))}
          </div>
          <a href="#/schedule">Lịch học →</a>
          <button
            disabled={!!d.checkedInAt || job.busy}
            onClick={() =>
              job.run(
                'checkIn',
                { body: { expectedDate: d.studyDate } },
                r => {
                  job.notify('Đã điểm danh · +' + r.xpAwarded + ' XP');
                  day.reload();
                  xp.reload();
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
        </div>
      </div>
      <Status job={job} />
    </section>
  );
}
function Tiles() {
  return (
    <section>
      <div className="section-title">
        <h2>Hôm nay học gì?</h2>
        <span>Chọn một kỹ năng hoặc tiếp tục theo lịch.</span>
      </div>
      <div className="skill-grid">
        {tiles.map(k => {
          const [, art, tone, label, line, badge] = skills[k];
          return (
            <a
              href={'#/' + k}
              key={k}
              className={'taped ' + tone}
            >
              <small>{badge}</small>
              <h2>{label}</h2>
              <span>{line}</span>
              <SkillArt kind={art} />
            </a>
          );
        })}
      </div>
    </section>
  );
}
export function PlanProgress({ plan }: { plan: Schema['Plan'] }) {
  const data = useQuery('listTasks', {
    query: { planId: plan.planId, limit: 1 },
  });
  return (
    <Remote data={data}>
      {s =>
        !s.total ? (
          <div className="plan-progress">
            <b>Đã hết bài bắt buộc</b>
            <a href="#/schedule">Xem tổng kết →</a>
          </div>
        ) : (
          <div className="plan-progress">
            <b>{Math.round(s.percent)}%</b> chặng đường đến {plan.goalLevel}
            <progress
              max={100}
              value={s.percent}
              aria-label="Tiến độ lộ trình"
            />
            <div className="split">
              <span>
                Bài đã học
                <b>
                  {s.completed}/{s.total}
                </b>
              </span>
              <span>
                Dự kiến hoàn thành
                <b>{plan.estimatedEndDate.split('-').reverse().join('/')}</b>
              </span>
            </div>
          </div>
        )
      }
    </Remote>
  );
}
export function PlanPanels() {
  const { day } = useSummaryData()!,
    plan = day.value?.plan,
    path = useQuery('getPath', plan ? { path: { pathId: plan.pathId } } : null);
  const lessons = new Map(
    path.value?.groups.flatMap(g =>
      g.items.map(({ lesson }) => [lesson.lessonId, lesson] as const)
    )
  );
  return (
    <Remote data={day}>
      {d => {
        const active = d.tasks.filter(
          t => !['Cancelled', 'Exempt'].includes(t.timing)
        );
        const next = nextTask(active);
        const completed = active.filter(t => t.completedAttemptId).length;
        return (
          <div className="book-columns">
            <section className="paper sand taped daily">
              <div className="bar">
                <h2>
                  <SkillArt kind="Grammar" />
                  Kế hoạch hôm nay.
                </h2>
                <b className="tally">
                  {active.length ? completed + '/' + active.length : '0'}
                  <small>bài</small>
                </b>
              </div>
              <div className="bar">
                <a href="#/schedule">Xem lịch & bài học bù →</a>
                <small>
                  {d.studyDate} · UTC{d.utcOffset}
                </small>
              </div>
              {active.length > 0 && (
                <progress
                  aria-label="Số bài đã xong hôm nay"
                  value={completed}
                  max={active.length}
                />
              )}
              {d.tasks.length ? (
                d.tasks.map(t => (
                  <Task
                    key={t.studyTaskId}
                    lesson={lessons.get(t.lessonId)}
                    next={t === next}
                    task={t}
                  />
                ))
              ) : (
                <p>
                  Hôm nay không có bài theo lịch.{' '}
                  <a href="#/lessons">Khám phá bài học</a>
                </p>
              )}
              {d.upcomingPlan && (
                <p>
                  Mục tiêu mới {d.upcomingPlan.goalLevel} từ{' '}
                  {d.upcomingPlan.startsOn}
                </p>
              )}
              <div className="daily-foot">
                <b>
                  {plan ? plan.dailyMinutes + ' phút mỗi ngày' : 'Tự học tự do'}
                </b>
                <a href="#/goals">
                  {plan?.state === 'Finished'
                    ? 'Chọn mục tiêu tiếp theo'
                    : 'Đổi mục tiêu'}
                </a>
              </div>
            </section>
            <section className="paper roadmap">
              <div className="bar">
                <h2>
                  <SkillArt kind="Roadmap" />
                  Lộ trình.
                </h2>
                <a href="#/paths">Mở →</a>
              </div>
              {plan ? (
                <>
                  <PlanProgress plan={plan} />
                  <Remote data={path}>
                    {p => (
                      <div className="chapters">
                        {p.groups.map((g, i) => (
                          <a
                            key={g.groupId}
                            href={'#/paths/' + p.pathId + '?group=' + g.groupId}
                          >
                            <small>
                              Chương {i + 1} · {g.items.length} bài
                            </small>
                            {g.title}
                          </a>
                        ))}
                      </div>
                    )}
                  </Remote>
                </>
              ) : (
                <a href="#/goals">Lập lịch học</a>
              )}
              <a
                className="action"
                href="#/progress"
              >
                Lịch sử học tập →
              </a>
            </section>
          </div>
        );
      }}
    </Remote>
  );
}
export function Today() {
  const { day } = useSummaryData()!,
    board = useQuery('getLeaderboard', {
      query: { period: 'Month', limit: 5 },
    }),
    news = useQuery('listNotifications', { query: { limit: 4 } });
  return (
    <>
      <Remote data={day}>{d => <Greeting d={d} />}</Remote>
      <Tiles />
      <PlanPanels />
      {import.meta.env.MODE !== 'mock' && <Suggestions compact />}
      <div className="book-columns">
        <section className="paper coral graph taped">
          <div className="bar">
            <h2>
              <SkillArt kind="Progress" />
              Xếp hạng XP tháng.
            </h2>
            <a href="#/ranking">Tất cả →</a>
          </div>
          <Remote data={board}>
            {s =>
              s.items.length ? (
                s.items.map((r, i) => (
                  <div
                    key={i}
                    className="bar slip"
                  >
                    <b>
                      #{r.rank}　{r.displayName} {r.isMe && '(bạn)'}
                    </b>
                    <span>
                      Cấp {r.levelNo}　<b>{r.periodXp} XP</b>
                    </span>
                  </div>
                ))
              ) : (
                <p>Chưa có xếp hạng tháng này.</p>
              )
            }
          </Remote>
        </section>
        <section className="paper pink">
          <div className="bar">
            <h2>
              <SkillArt kind="Bell" />
              Bảng tin.
            </h2>
            <a href="#/notifications">Thông báo →</a>
          </div>
          <Remote data={news}>
            {s =>
              s.items.length ? (
                s.items.map(n => (
                  <a
                    className="slip"
                    key={n.notificationId}
                    href="#/notifications"
                  >
                    {!n.readAt && '● '}
                    {n.title}
                  </a>
                ))
              ) : (
                <p>
                  Chưa có thông báo. <a href="#/khoa-hoc">Khám phá lớp học →</a>
                </p>
              )
            }
          </Remote>
        </section>
      </div>
    </>
  );
}
