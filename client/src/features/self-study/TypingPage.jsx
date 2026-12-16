import { useState } from 'react';
import { typingGroups, typingPath } from './managedMaterials.js';
import { Link } from './StudyControls.jsx';
import { LessonPath } from './StudyUI.jsx';
import {
  MaterialHeader,
  MaterialHistory,
  MaterialStats,
  EmptyMaterial,
  MaterialFilter,
  MaterialLink,
  matchesQuery,
  visible,
} from './MaterialCatalog.jsx';
import {
  useStudyMode,
  MaterialModes,
  MaterialRunner,
  availableMode,
} from './MaterialPractice.jsx';

export function TypingPage(ctx) {
  const { parts, data } = ctx;
  const [query, setQuery] = useState('');
  const [level, setLevel] = useState('');
  const [sessionHeading, setSessionHeading] = useState(null);
  const [selection, setMode] = useStudyMode(ctx, 'translate');
  const catalog = typingGroups(data.materials);
  const group = catalog.find(pack => pack.id === parts[1]);
  if (parts[1] && !group) return <EmptyMaterial back="/go-cau" />;

  if (group) {
    const lessons = visible(group.lessons);
    const lesson = group.lessons.find(item => item.id === parts.join('/'));
    const groupRoute = '/go-cau/' + group.id;
    if (parts[2] && !lesson) return <EmptyMaterial back={groupRoute} />;

    if (lesson) {
      const mode = availableMode(lesson, selection);
      const heading =
        sessionHeading?.activityId === lesson.id && sessionHeading.mode === mode
          ? sessionHeading
          : null;
      return (
        <>
          <MaterialHeader
            title={heading?.title ?? lesson.title}
            kind="Typing"
            sub={(heading?.itemCount ?? lesson.itemCount) + ' câu'}
            back={groupRoute}
          />
          <MaterialModes
            material={lesson}
            {...{ mode, setMode }}
          />
          <MaterialRunner
            material={lesson}
            {...{ mode, ctx }}
            back={groupRoute}
            onSessionHeadingChange={setSessionHeading}
          />
          <p className="study-note">
            Bài gõ đối chiếu với kho đáp án mẫu. Một số cách dịch đúng có thể
            chưa có trong kho.
          </p>
        </>
      );
    }

    const completed = lessons.filter(item =>
      data.done.includes(item.id)
    ).length;
    const sentenceCount = lessons.reduce(
      (total, item) => total + item.itemCount,
      0
    );
    return (
      <>
        <MaterialHeader
          title={group.title}
          kind="Typing"
          sub={sentenceCount + ' câu · ' + lessons.length + ' bài'}
          back="/go-cau"
        />
        <section className="study-card">
          <div className="study-between">
            <h2>Danh sách bài học</h2>
            <span className="study-tag">
              {completed}/{lessons.length} bài đã học
            </span>
          </div>
          <LessonPath
            lessons={lessons}
            done={data.done}
          />
          {!lessons.length && (
            <p className="study-empty">Chưa có bài được công bố.</p>
          )}
        </section>
        <MaterialHistory
          ctx={ctx}
          kind="Typing"
          scope={'go-cau/' + group.id + '/'}
        />
      </>
    );
  }

  const published = catalog
    .map(pack => ({ ...pack, lessons: visible(pack.lessons) }))
    .filter(pack => pack.lessons.length);
  const filtering = Boolean(query.trim() || level);
  const matches = filtering
    ? published.flatMap(pack =>
        pack.lessons
          .filter(
            item =>
              (!level || item.level === level) &&
              matchesQuery(`${pack.title} ${item.title}`, query)
          )
          .map(item => ({ item, topic: pack.title }))
      )
    : [];
  const routes = published.filter(pack => pack.id.startsWith('lo-trinh-'));
  const topics = published.filter(pack => !pack.id.startsWith('lo-trinh-'));
  const recommended =
    !filtering &&
    routes.find(pack => pack.id === 'lo-trinh-' + data.level.toLowerCase());
  const count = filtering ? matches.length : published.length;
  return (
    <>
      <MaterialHeader
        title="Học qua gõ câu"
        kind="Typing"
        action={
          recommended && {
            to: '/go-cau/' + recommended.id,
            label: 'Mở lộ trình ' + recommended.level,
          }
        }
      />
      <MaterialStats
        ctx={ctx}
        kind="Typing"
      />
      <section className="study-card">
        <h2>Chọn bài luyện</h2>
        <MaterialFilter {...{ query, setQuery, level, setLevel, count }} />
        {filtering && matches.length > 0 && (
          <div className="study-grid">
            {matches.map(({ item, topic }) => (
              <MaterialLink
                key={item.id}
                title={item.title}
                sub={topic + ' · ' + item.itemCount + ' câu'}
                tag={item.level === '—' ? undefined : item.level}
                to={'/' + item.id}
                kind="Typing"
              />
            ))}
          </div>
        )}
        {!filtering && routes.length > 0 && (
          <section className="study-catalog-section">
            <h3>Lộ trình theo trình độ</h3>
            <div className="study-feature-grid">
              {routes.map(pack => (
                <MaterialLink
                  key={pack.id}
                  title={pack.title}
                  sub={pack.lessons.length + ' bài'}
                  icon={pack.level}
                  to={'/go-cau/' + pack.id}
                  tag={pack === recommended ? 'Cấp của bạn' : undefined}
                  feature
                  showArrow={pack.level !== 'C2'}
                />
              ))}
            </div>
          </section>
        )}
        {!filtering && topics.length > 0 && (
          <section className="study-catalog-section">
            <h3>Luyện theo tình huống</h3>
            <div className="study-grid">
              {topics.map(pack => (
                <MaterialLink
                  key={pack.id}
                  title={pack.title}
                  sub={pack.lessons.length + ' bài'}
                  tag={
                    pack.level !== '—' &&
                    pack.lessons.every(item => item.level === pack.level)
                      ? pack.level
                      : undefined
                  }
                  to={'/go-cau/' + pack.id}
                  kind="Typing"
                  showArrow={false}
                />
              ))}
            </div>
          </section>
        )}
        {!count && <p className="study-empty">Không có bài phù hợp.</p>}
      </section>
      <MaterialHistory
        ctx={ctx}
        kind="Typing"
      />
    </>
  );
}

export function RoadmapStudy({ data }) {
  const pack = typingPath(data.materials, data.level);
  if (!pack)
    return (
      <EmptyMaterial
        back="/go-cau"
        msg="Chưa có bài gõ trong lộ trình tự học."
      />
    );
  const lessons = visible(pack.lessons);
  const finished = lessons.filter(lesson =>
    data.done.includes(lesson.id)
  ).length;
  const percent = Math.round((100 * finished) / lessons.length);
  return (
    <>
      <MaterialHeader
        title="Lộ trình học tập"
        kind="Roadmap"
        sub={['Trình độ ' + data.level, 'Mục tiêu ' + data.targetLevel].join(
          ' · '
        )}
        action={{ to: '/go-cau/' + pack.id, label: 'Mở lộ trình gõ câu' }}
      />
      <section className="study-card study-roadmap">
        <div className="study-roadmap-meter">
          <h2>Lộ trình tự học {pack.level}</h2>
          <strong>{percent}%</strong>
          <p>
            {finished}/{lessons.length} bài gõ đã học
          </p>
          <progress
            aria-label="Tiến độ lộ trình gõ câu"
            value={finished}
            max={lessons.length}
          />
          <div className="study-actions">
            <Link to="/ngu-phap">Ngữ pháp</Link>
            <Link to="/tu-vung">Từ vựng</Link>
          </div>
        </div>
        <LessonPath
          lessons={lessons}
          done={data.done}
        />
      </section>
    </>
  );
}
