import { useState } from 'react';
import { useRemote } from '../../shared/api/useRemote.js';
import { AudioButton } from '../self-study/StudyControls.jsx';
import { Runner } from '../self-study/Runner.jsx';
import { LoadState } from '../../shared/ui/LoadState.jsx';

export function CurriculumVocabularyPage({ groupId, context }) {
  const remote = useRemote(
    '/demo/curriculum-vocabulary/' + groupId,
    context.data.id
  );
  const [mode, setMode] = useState('flash');
  const group = remote.value;
  const modes = [
    ['flash', 'Thẻ ghi nhớ'],
    ['spell', 'Gõ từ'],
  ];
  if (group && new Set(group.words.map(word => word.meaning)).size > 1)
    modes.splice(1, 0, ['meaning', 'Chọn nghĩa']);
  const back = '/lo-trinh';
  return (
    <>
      <header className="study-head study-vocabulary">
        <div>
          <span className="study-kicker">ESTUDY · GIÁO TRÌNH</span>
          <h1>📒 {group?.title || 'Từ vựng giáo trình'}</h1>
          {group && (
            <p>
              {group.level} · {group.words.length} mục từ
            </p>
          )}
        </div>
        <a
          className="btn"
          href={'#' + back}
        >
          ← Về giáo trình
        </a>
      </header>
      <LoadState remote={remote} />
      {group && (
        <>
          <div
            className="study-modes"
            aria-label="Chế độ luyện"
          >
            {modes.map(([key, label]) => (
              <button
                key={key}
                className={mode === key ? 'selected' : ''}
                aria-pressed={mode === key}
                onClick={() => setMode(key)}
              >
                {label}
              </button>
            ))}
          </div>
          <Runner
            key={mode}
            ctx={context}
            back={back}
            activity={{
              id: group.id,
              title: group.title,
              level: group.level,
              module: 'Vocabulary',
              mode,
              items: group.words.map(word => ({
                id: word.id,
                type:
                  mode === 'flash'
                    ? 'confirm'
                    : mode === 'meaning'
                      ? 'choice'
                      : 'text',
              })),
            }}
          />
          <section className="study-card">
            <details>
              <summary>Từ và ví dụ trong nhóm</summary>
              <div className="study-wordlist">
                {group.words.map(word => (
                  <div key={word.id}>
                    <div>
                      <b>{word.displayTerm}</b> · {word.meaning}
                      {word.example && <small>{word.example}</small>}
                    </div>
                    <AudioButton
                      text={word.displayTerm}
                      data={context.data}
                      notify={context.notify}
                    />
                  </div>
                ))}
              </div>
            </details>
          </section>
        </>
      )}
    </>
  );
}
