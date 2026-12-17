import { useState } from 'react';
import { AudioButton } from './StudyControls.jsx';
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

export function GrammarPage(ctx) {
  const { parts, data, notify } = ctx;
  const [query, setQuery] = useState('');
  const [level, setLevel] = useState('');
  const [selection, setMode] = useStudyMode(ctx, 'choice');
  const lesson = data.materials.find(item => item.id === parts.join('/'));
  if (parts[1] && !lesson) return <EmptyMaterial back="/ngu-phap" />;
  if (lesson) {
    const mode = availableMode(lesson, selection);
    return (
      <>
        <MaterialHeader
          title={lesson.title}
          kind="Grammar"
          sub={[lesson.level, lesson.itemCount + ' câu luyện riêng']
            .filter(Boolean)
            .join(' · ')}
          back="/ngu-phap"
        />
        <section className="study-card grammar-notebook">
          <h2>Quy tắc cần nhớ</h2>
          <p className="study-rule study-material-body">{lesson.body}</p>
          {lesson.examples?.length > 0 && (
            <>
              <h3>Ví dụ</h3>
              {lesson.examples.map((text, index) => (
                <div
                  key={index}
                  className="study-example"
                >
                  <span>{text}</span>
                  <AudioButton
                    {...{ text, data, notify }}
                    aria-label={'Nghe ' + text}
                  >
                    Nghe
                  </AudioButton>
                </div>
              ))}
            </>
          )}
          {lesson.notes?.length > 0 && (
            <>
              <h3>Lỗi thường gặp</h3>
              {lesson.notes.map((text, index) => (
                <p
                  key={index}
                  className="study-hint"
                >
                  {text}
                </p>
              ))}
            </>
          )}
        </section>
        <MaterialModes
          material={lesson}
          {...{ mode, setMode }}
        />
        <MaterialRunner
          material={lesson}
          {...{ mode, ctx }}
          back="/ngu-phap"
        />
      </>
    );
  }

  const filtered = visible(data.materials).filter(
    item => matchesQuery(item.title, query) && (!level || item.level === level)
  );
  return (
    <>
      <MaterialHeader
        title="Ngữ pháp"
        kind="Grammar"
      />
      <MaterialStats
        ctx={ctx}
        kind="Grammar"
      />
      <section className="study-card">
        <h2>Chủ điểm ngữ pháp</h2>
        <MaterialFilter
          {...{ query, setQuery, level, setLevel }}
          count={filtered.length}
        />
        {[...new Set(filtered.map(item => item.level))].map(groupLevel => (
          <section
            className="study-catalog-section"
            key={groupLevel || 'general'}
          >
            <h3>
              {!groupLevel || groupLevel === '—'
                ? 'Ôn tổng hợp'
                : 'Trình độ ' + groupLevel}
            </h3>
            <div className="study-grid">
              {filtered
                .filter(item => item.level === groupLevel)
                .map((item, index) => (
                  <MaterialLink
                    key={item.id}
                    icon={
                      data.done.includes(item.id)
                        ? '✓'
                        : String(index + 1).padStart(2, '0')
                    }
                    title={item.title}
                    sub={item.itemCount + ' câu · Lý thuyết và bài tập'}
                    tag={data.done.includes(item.id) ? 'Đã học' : undefined}
                    kind="Grammar"
                    to={'/' + item.id}
                    showArrow={false}
                  />
                ))}
            </div>
          </section>
        ))}
        {!filtered.length && (
          <p className="study-empty">Chưa có chủ điểm phù hợp.</p>
        )}
      </section>
      <MaterialHistory
        ctx={ctx}
        kind="Grammar"
      />
    </>
  );
}
