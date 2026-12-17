import { useState } from 'react';
import { AudioButton } from './StudyControls.jsx';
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
  ModePicker,
  MaterialModes,
  MaterialRunner,
  availableMode,
} from './MaterialPractice.jsx';

export function PronunciationPage(ctx) {
  const { parts, data, patch, notify } = ctx;
  const [selection, setMode] = useStudyMode(ctx, 'imitate');
  const [query, setQuery] = useState('');
  const [savingAccent, setSavingAccent] = useState(false);
  async function changeAccent(accent) {
    if (accent === data.accent) return;
    setSavingAccent(true);
    try {
      await patch({ accent });
      notify('Đã đổi giọng học mặc định toàn hệ thống sang ' + accent + '.');
    } catch {
    } finally {
      setSavingAccent(false);
    }
  }

  // Normalize copied hashes for IPA names, which can arrive with lower-case escape sequences.
  const id = parts[1] ? 'phat-am/' + normalizeSoundRoute(parts[1]) : '';
  const lesson = data.materials.find(item => item.id === id);
  if (parts[1] && !lesson) return <EmptyMaterial back="/phat-am" />;
  if (lesson) {
    const mode = availableMode(lesson, selection);
    return (
      <>
        <MaterialHeader
          title={lesson.title}
          kind="Pronunciation"
          sub={lesson.topic}
          back="/phat-am"
        />
        <section className="study-card pronunciation-guide">
          <div className="study-between">
            <h2>Vị trí miệng và luồng hơi</h2>
            <span className="study-ipa">/{lesson.symbol}/</span>
          </div>
          <p className="study-rule study-material-body">{lesson.body}</p>
          {lesson.pairs.map(({ en, vi }, index) => (
            <div
              className="study-example"
              key={index}
            >
              <b>{en}</b>
              <AudioButton
                text={en}
                {...{ data, notify }}
              >
                🔊 Nghe
              </AudioButton>
              {vi && (
                <>
                  <span>Đối chiếu: {vi}</span>
                  <AudioButton
                    text={vi}
                    {...{ data, notify }}
                  >
                    🔊
                  </AudioButton>
                </>
              )}
            </div>
          ))}
        </section>
        <MaterialModes
          material={lesson}
          {...{ mode, setMode }}
        />
        <MaterialRunner
          material={lesson}
          {...{ mode, ctx }}
          back="/phat-am"
        />
      </>
    );
  }

  const rows = visible(data.materials).filter(sound =>
    matchesQuery(
      [sound.symbol, sound.title, sound.pairs[0]?.en, sound.topic].join(' '),
      query
    )
  );
  return (
    <>
      <MaterialHeader
        title="Phát âm"
        kind="Pronunciation"
      />
      <MaterialStats
        ctx={ctx}
        kind="Pronunciation"
      />
      <section className="study-card">
        <div className="study-between">
          <h2>Bảng âm IPA & âm cuối</h2>
          <ModePicker
            modes={[
              ['Anh-Anh', 'Anh-Anh'],
              ['Anh-Mỹ', 'Anh-Mỹ'],
            ]}
            mode={data.accent}
            setMode={changeAccent}
            disabled={savingAccent}
          />
        </div>
        <MaterialFilter
          {...{ query, setQuery }}
          count={rows.length}
        />
        <div className="study-sound-groups">
          {[...new Set(rows.map(sound => sound.topic))].map(group => (
            <section
              className="study-sound-group"
              key={group || 'general'}
            >
              <h3>
                {group || 'Luyện tổng hợp'}{' '}
                <small>
                  {rows.filter(sound => sound.topic === group).length} âm
                </small>
              </h3>
              <div className="study-sounds">
                {rows
                  .filter(sound => sound.topic === group)
                  .map(sound => {
                    const example = sound.pairs[0]?.en;
                    return (
                      <div
                        className="study-sound"
                        key={sound.id}
                      >
                        <a href={'#/' + sound.id}>
                          <b>/{sound.symbol}/</b>
                          <small>{example}</small>
                        </a>
                        {example && (
                          <AudioButton
                            text={example}
                            {...{ data, notify }}
                          >
                            Nghe
                            <span className="study-sr-only"> {example}</span>
                          </AudioButton>
                        )}
                      </div>
                    );
                  })}
              </div>
            </section>
          ))}
        </div>
        {!rows.length && (
          <p className="study-empty">Không tìm thấy âm phù hợp.</p>
        )}
      </section>
      <MaterialHistory
        ctx={ctx}
        kind="Pronunciation"
      />
    </>
  );
}

function normalizeSoundRoute(value) {
  try {
    const symbol = decodeURIComponent(value);
    return symbol === 'iː' ? 'i-long' : encodeURIComponent(symbol);
  } catch {
    return value;
  }
}
