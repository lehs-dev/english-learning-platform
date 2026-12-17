import { LoadState } from '../../shared/ui/LoadState.jsx';
import { contentDefault } from '../self-study/data/authoredCatalog.js';
import { typingPath } from '../self-study/managedMaterials.js';
import { LearnerPanel } from './LearnerPanel.jsx';
import { SkillArt } from '../../shared/ui/SkillArt.jsx';
import { skillByRoute } from '../self-study/StudyUI.jsx';
import {
  LearnerActivity,
  LearnerRanking,
  LearnerHistory,
} from './LearnerProgress.jsx';

export function LearnerHome({
  data,
  catalog,
  site,
  check,
  busy,
  openDictionary,
  materials,
}) {
  const done = data.dailyPlan.filter(item =>
    data.todayDone.includes(item.completionKey)
  );
  const next = data.dailyPlan.find(
    item => !data.todayDone.includes(item.completionKey)
  );
  const cards = contentDefault.modules.filter(
    module => !module.hidden && module.id !== 'tu-dien'
  );
  const pack = typingPath(data.materials ?? [], data.level);
  const lessons = pack?.lessons.filter(lesson => !lesson.isArchived) ?? [];
  const count = lessons.filter(lesson => data.done.includes(lesson.id)).length;
  const today = data.weeklyActivity.at(-1).date;
  return (
    <>
      {site.value?.announcement && (
        <div className="site-announcement">{site.value.announcement}</div>
      )}
      <section className="greeting panel cream home61-hero">
        <div className="home61-intro">
          <div>
            <span className="home61-kicker">HÀNH TRÌNH TIẾNG ANH CỦA BẠN</span>
            <h1>
              Chào {data.name}! <span>✦</span>
            </h1>
            <p>
              Học mỗi ngày một chút, tiến gần hơn đến mục tiêu{' '}
              {data.targetLevel}.
            </p>
            <div className="actions">
              <a
                className="btn dark"
                href={next ? '#/' + next.id : '#/lo-trinh'}
              >
                {next ? 'Tiếp tục học →' : 'Xem lộ trình →'}
              </a>
              <button
                className="btn"
                onClick={() => openDictionary()}
              >
                📖 Tra từ nhanh
              </button>
            </div>
          </div>
          <img
            className="home61-owl"
            src="/owl-estudy.svg"
            alt=""
          />
        </div>
        <div
          className="streak"
          data-tour="learner-streak"
        >
          <span className="date">
            <small>Hôm nay</small>
            <b>
              {Number(today.slice(8))} Th {Number(today.slice(5, 7))}
            </b>
          </span>
          <div className="streak-label">
            🔥 <b>{data.streak} ngày</b>
            <small>Chuỗi học tập</small>
          </div>
          <div>
            <small>Mục tiêu mỗi ngày</small>
            <b>{data.minutes} phút</b>
          </div>
          <ol
            className="academic-streak-week"
            aria-label="Ngày có hoạt động trong 7 ngày qua"
          >
            {data.weeklyActivity.map(day => (
              <li
                key={day.date}
                className={day.sessions || day.checkedIn ? 'active' : ''}
              >
                <time
                  dateTime={day.date}
                  aria-label={`${day.date} · ${day.sessions || day.checkedIn ? 'Có hoạt động' : 'Chưa có hoạt động'}`}
                >
                  {day.date.slice(8)}
                </time>
              </li>
            ))}
          </ol>
          <button
            className="btn red"
            onClick={check}
            disabled={busy || Boolean(data.day)}
          >
            {data.day ? '✓ Đã điểm danh' : '🔥 Điểm danh'}
          </button>
        </div>
      </section>
      <div className="home-title">
        <h2>{contentDefault.site.homeTitle}</h2>
        <span>— Học mỗi ngày một chút, đều đặn là được.</span>
      </div>
      <div
        className="feature-grid"
        data-tour="learner-modules"
      >
        {cards.map(module => (
          <a
            key={module.id}
            href={'#/' + module.id}
            className={'feature ' + module.color}
          >
            <small className="pill">{module.count.toUpperCase()}</small>
            <b>{module.short || module.name}</b>
            <small>{module.desc}</small>
            <span
              className="feature-art"
              aria-hidden="true"
            >
              <SkillArt kind={skillByRoute[module.id] ?? 'Teacher'} />
            </span>
          </a>
        ))}
      </div>
      <LearnerPanel
        title="Khóa học đã xuất bản"
        color="blue"
        extra={<a href="#/khoa-hoc">Xem tất cả →</a>}
      >
        <LoadState
          remote={catalog}
          loading="Đang tải khóa học…"
        />
        {catalog.value?.items.length === 0 && <p>Chưa có khóa học xuất bản.</p>}
        <div className="study-grid">
          {catalog.value?.items.slice(0, 3).map(course => (
            <a
              key={course.id}
              className="study-tile"
              href={'#/khoa-hoc/' + course.id}
            >
              <span className="study-tile-icon">📘</span>
              <div>
                <b>{course.title}</b>
                <small>
                  {course.level}
                  {course.teacherName && ` · ${course.teacherName}`}
                </small>
              </div>
              <span>›</span>
            </a>
          ))}
        </div>
      </LearnerPanel>
      <div className="split">
        <LearnerPanel
          title="🗒️ Kế hoạch hôm nay"
          tour="learner-plan"
          color="yellow"
          extra={
            data.dailyPlan.length > 0 && (
              <span className="ring">
                {done.length}/{data.dailyPlan.length}
                <small>bài</small>
              </span>
            )
          }
        >
          <div className="rows">
            {data.dailyPlan.map(item => (
              <a
                className={
                  'line ' +
                  (item.completionKey === next?.completionKey
                    ? 'highlight'
                    : '')
                }
                key={item.completionKey}
                href={'#/' + item.id}
              >
                <span className="line-icon">
                  {done.includes(item) ? '✅' : '◯'}
                </span>
                <div>
                  <small>{item.type}</small>
                  <b>{item.title}</b>
                </div>
                <span>
                  {done.includes(item)
                    ? 'Đã học'
                    : item.remainingMinutes < item.minutes
                      ? `Còn ${item.remainingMinutes} phút`
                      : `${item.minutes} phút`}{' '}
                  ›
                </span>
              </a>
            ))}
          </div>
          {data.dailyPlan.length === 0 && (
            <p>
              Chưa có bài gợi ý phù hợp với trình độ và thời lượng hiện tại. Bạn
              có thể mở lộ trình để học thêm.
            </p>
          )}
          {data.dailyPlan.length > 0 && !next && (
            <p>Đã hoàn thành các bài gợi ý hôm nay.</p>
          )}
          <div className="plan-foot">
            <b>
              Bài đã làm · {done.reduce((sum, item) => sum + item.minutes, 0)}/
              {data.minutes} phút ước tính
            </b>
          </div>
        </LearnerPanel>
        <LearnerPanel
          title="🗺️ Lộ trình & giáo trình"
          tour="learner-road"
          extra={<a href="#/lo-trinh">Mở →</a>}
        >
          <LoadState
            remote={materials}
            loading="Đang tải lộ trình tự học…"
          />
          {pack && (
            <div className="road-stat">
              <strong>{Math.round((count * 100) / lessons.length)}%</strong>
              <p>
                {count}/{lessons.length} bài gõ trong lộ trình {pack.level}
              </p>
            </div>
          )}
          {data.curriculum ? (
            <>
              <p>
                <b>{data.curriculum.title}</b> · {data.curriculum.completed}/
                {data.curriculum.total} mục đã học
              </p>
              <a
                className="btn"
                href={'#/lo-trinh/' + data.curriculum.id}
              >
                Tiếp tục giáo trình →
              </a>
            </>
          ) : (
            <a
              className="btn"
              href="#/lo-trinh"
            >
              Chọn giáo trình →
            </a>
          )}
        </LearnerPanel>
      </div>
      <LearnerActivity data={data} />
      <div className="split">
        <LearnerRanking account={data} />
        <LearnerHistory
          data={data}
          short
        />
      </div>
    </>
  );
}
