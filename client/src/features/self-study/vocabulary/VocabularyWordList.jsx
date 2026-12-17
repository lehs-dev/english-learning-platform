import { useState } from 'react';
import { AudioButton, Button } from '../StudyControls.jsx';

export function VocabularyWordList({ words, ctx, empty, manage = false }) {
  const { data, patch, notify, openDictionary } = ctx;
  const [selected, setSelected] = useState('');
  const sets = data.customSets || [];
  if (!words.length) return <p className="vocab-empty">{empty}</p>;
  return (
    <>
      {manage && sets.length > 0 && (
        <label className="vocab-manage-select">
          <span>Thêm từ vào bộ</span>
          <select
            aria-label="Chọn bộ từ"
            value={selected}
            onChange={event => setSelected(event.target.value)}
          >
            <option value="">Chọn bộ để thêm từ</option>
            {sets.map(set => (
              <option
                key={set.id}
                value={set.id}
              >
                {set.name}
              </option>
            ))}
          </select>
        </label>
      )}
      <div className="vocab-wordlist">
        {words.map(word => {
          const saved = data.saved.includes(word.en);
          const due = data.srs?.[word.en]?.due;
          return (
            <article
              key={word.id}
              className="vocab-word-row"
            >
              <button
                type="button"
                className="vocab-word-main"
                onClick={() => openDictionary(word.en)}
              >
                <span
                  className="vocab-word-index"
                  aria-hidden="true"
                >
                  {String(words.indexOf(word) + 1).padStart(2, '0')}
                </span>
                <span className="vocab-word-copy">
                  <strong>{word.en}</strong>
                  <span className="vocab-word-definition">
                    {word.ipaUS || word.ipa ? (
                      <span className="vocab-word-ipa">
                        {word.ipaUS || word.ipa}
                      </span>
                    ) : null}
                    {word.vi && <span>{word.vi}</span>}
                  </span>
                </span>
              </button>
              <div className="vocab-word-badges">
                {word.level && <span className="study-tag">{word.level}</span>}
                {manage && due && (
                  <span className="vocab-due-badge">Ôn {due}</span>
                )}
              </div>
              <div className="vocab-word-actions">
                <AudioButton
                  text={word.en}
                  {...{ data, notify }}
                >
                  🔊 Nghe
                </AudioButton>
                {manage && sets.some(set => set.id === selected) && (
                  <Button
                    onClick={() =>
                      patch(previous => ({
                        customSets: previous.customSets.map(set =>
                          set.id === selected
                            ? {
                                ...set,
                                words: [...new Set([...set.words, word.en])],
                              }
                            : set
                        ),
                      })).catch(() => {})
                    }
                  >
                    Thêm vào bộ
                  </Button>
                )}
                {manage ? (
                  <Button
                    onClick={() =>
                      patch(previous => ({
                        saved: previous.saved.filter(term => term !== word.en),
                      })).catch(() => {})
                    }
                  >
                    Bỏ lưu
                  </Button>
                ) : (
                  <Button
                    disabled={saved}
                    onClick={() =>
                      patch(previous => ({
                        saved: [...new Set([...previous.saved, word.en])],
                      })).catch(() => {})
                    }
                  >
                    {saved ? '✓ Đã lưu' : '☆ Lưu'}
                  </Button>
                )}
              </div>
            </article>
          );
        })}
      </div>
    </>
  );
}
