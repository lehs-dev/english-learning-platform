import React, { useState } from 'react';
import { Button, AudioButton } from './StudyControls.jsx';
import {
  MaterialHeader,
  MaterialHistory,
  MaterialStats,
  EmptyMaterial,
  MaterialFilter,
  matchesQuery,
  visible,
} from './MaterialCatalog.jsx';
import {
  useStudyMode,
  MaterialModes,
  MaterialRunner,
  availableMode,
} from './MaterialPractice.jsx';

export function ReadingPage(ctx) {
  const { parts, data, notify, openDictionary } = ctx;
  const [query, setQuery] = useState('');
  const [level, setLevel] = useState('');
  const [selection, setMode] = useStudyMode(ctx, 'comprehension');
  const [bilingual, setBilingual] = useState(false);
  if (parts[1] === 'tung-cau') return <TranslationPage ctx={ctx} />;

  const lesson = data.materials.find(item => item.id === parts.join('/'));
  if (parts[1] && !lesson) return <EmptyMaterial back="/luyen-dich-thuat" />;
  if (lesson) {
    const mode = availableMode(lesson, selection);
    const fullText = lesson.pairs.map(pair => pair.en).join(' ');
    return (
      <>
        <MaterialHeader
          title={lesson.title}
          kind="Reading"
          back="/luyen-dich-thuat"
          sub={[
            lesson.level,
            lesson.topic,
            fullText.trim().split(/\s+/).length + ' từ',
          ]
            .filter(Boolean)
            .join(' · ')}
        />
        {mode !== 'translate' && (
          <section
            className={
              bilingual
                ? 'study-card reading-sheet is-bilingual'
                : 'study-card reading-sheet'
            }
          >
            <div className="study-between">
              <h2>Bài đọc</h2>
              <div className="study-actions">
                <AudioButton
                  text={fullText}
                  {...{ data, notify }}
                >
                  🔊 Nghe toàn bài
                </AudioButton>
                <Button
                  aria-pressed={bilingual}
                  onClick={() => setBilingual(!bilingual)}
                >
                  {bilingual ? 'Ẩn bản dịch' : 'Hiện bản dịch'}
                </Button>
              </div>
            </div>
            {lesson.pairs.map(({ en, vi }, index) => (
              <div
                className="study-paragraph"
                key={index}
              >
                <p
                  className="study-material-body"
                  lang="en"
                >
                  {en
                    .split(
                      /(\p{L}[\p{L}\p{M}]*(?:['’\-‐‑]\p{L}[\p{L}\p{M}]*)*)/u
                    )
                    .map((word, n) =>
                      /^\p{L}/u.test(word) ? (
                        <button
                          key={n}
                          className="study-inline-word"
                          onClick={() => openDictionary(word)}
                        >
                          {word}
                        </button>
                      ) : (
                        <React.Fragment key={n}>{word}</React.Fragment>
                      )
                    )}
                </p>
                {bilingual && (
                  <p className="muted study-material-body">
                    {vi || 'Chưa có bản dịch.'}
                  </p>
                )}
                <AudioButton
                  text={en}
                  {...{ data, notify }}
                >
                  🔊 Nghe đoạn {index + 1}
                </AudioButton>
              </div>
            ))}
            <div className="study-actions">
              {lesson.examples?.map((word, index) => (
                <Button
                  key={index}
                  onClick={() => openDictionary(word)}
                >
                  {word} ↗
                </Button>
              ))}
            </div>
            <small>Chạm vào từ để tra ngay bằng cú EStudy.</small>
          </section>
        )}
        <MaterialModes
          material={lesson}
          {...{ mode, setMode }}
        />
        <MaterialRunner
          material={lesson}
          {...{ mode, ctx }}
          back="/luyen-dich-thuat"
        />
      </>
    );
  }

  const filtered = visible(data.materials).filter(
    item =>
      item.id.startsWith('luyen-dich-thuat/bai-doc/') &&
      matchesQuery(item.title + ' ' + (item.topic || ''), query) &&
      (!level || item.level === level)
  );
  return (
    <>
      <MaterialHeader
        title="Đọc & dịch"
        kind="Reading"
        action={{
          to: '/luyen-dich-thuat/tung-cau/theo-bai',
          label: 'Luyện dịch từng câu',
        }}
      />
      <MaterialStats
        ctx={ctx}
        kind="Reading"
      />
      <section className="study-card">
        <h2>Thư viện bài đọc</h2>
        <MaterialFilter
          {...{ query, setQuery, level, setLevel }}
          count={filtered.length}
        />
        <div className="study-reading-grid">
          {filtered.map((article, index) => (
            <a
              key={article.id}
              className="study-tile study-reading-tile"
              href={'#/' + article.id}
            >
              <span
                className="reading-bookmark"
                aria-hidden="true"
              >
                {String(index + 1).padStart(2, '0')}
              </span>
              <span className="study-tag">
                {article.level || 'Tổng hợp'} · {article.itemCount} đoạn
              </span>
              <b>{article.title}</b>
              <p>{article.pairs[0]?.en}</p>
              <span className="study-reading-action">
                Mở bài đọc <span aria-hidden="true">→</span>
              </span>
            </a>
          ))}
        </div>
        {!filtered.length && (
          <p className="study-empty">Không có bài đọc phù hợp.</p>
        )}
      </section>
      <MaterialHistory
        ctx={ctx}
        kind="Reading"
      />
    </>
  );
}

function TranslationPage({ ctx }) {
  const { data, parts } = ctx;
  const requested = parts[2] === 'theo-bai' ? '' : parts.join('/');
  const all = data.materials.filter(item =>
    item.id.startsWith('luyen-dich-thuat/tung-cau/')
  );
  const rows = visible(all);
  const initial =
    all.find(item => item.id === requested) ??
    rows.find(item => item.level === data.level) ??
    rows[0];
  const [selected, setSelected] = useState(initial?.id);
  const lesson = all.find(item => item.id === selected);
  if (!lesson)
    return (
      <EmptyMaterial
        back="/luyen-dich-thuat"
        msg="Chưa có bộ câu để luyện dịch."
      />
    );
  const options = lesson.isArchived ? [lesson, ...rows] : rows;
  return (
    <>
      <MaterialHeader
        title="Luyện dịch từng câu"
        kind="Reading"
        back="/luyen-dich-thuat"
      />
      <section className="study-card">
        <label>
          Chọn bộ câu{' '}
          <select
            value={lesson.id}
            onChange={event => setSelected(event.target.value)}
          >
            {options.map(item => (
              <option
                key={item.id}
                value={item.id}
              >
                {item.title} · {item.level}
              </option>
            ))}
          </select>
        </label>
        <p>So sánh với bản dịch tham chiếu.</p>
      </section>
      <MaterialRunner
        material={lesson}
        mode="translate"
        ctx={ctx}
        back="/luyen-dich-thuat"
      />
    </>
  );
}
