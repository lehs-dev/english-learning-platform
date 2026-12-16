import { useState } from 'react';
import { AudioButton, Button } from '../StudyControls.jsx';

export function VocabularyWordList({ words, ctx, empty, manage = false }) {
  const { data, patch, notify, openDictionary } = ctx;
  const [selected, setSelected] = useState('');
  const sets = data.customSets || [];
  if (!words.length) return <p className="muted">{empty}</p>;
  return (
    <>
      {manage && sets.length > 0 && (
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
      )}
      <div className="study-wordlist">
        {words.map(word => {
          const saved = data.saved.includes(word.en);
          const due = data.srs?.[word.en]?.due;
          return (
            <div key={word.id}>
              <button
                type="button"
                className="study-word"
                onClick={() => openDictionary(word.en)}
              >
                <b>{word.en}</b>
                <small>
                  {[
                    word.ipaUS || word.ipa,
                    word.vi,
                    manage && due && 'Ôn ' + due,
                  ]
                    .filter(Boolean)
                    .join(' · ')}
                </small>
              </button>
              {word.level && <span className="study-tag">{word.level}</span>}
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
          );
        })}
      </div>
    </>
  );
}
