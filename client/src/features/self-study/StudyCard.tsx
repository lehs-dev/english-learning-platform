import { useState, useRef } from 'react';
import type { Schema } from '../../shared/api/v2';
import { InkInput } from '../../shared/ui/InkInput';
import { spelling } from '../../shared/formatting/spelling';
import { FeedbackMark } from '../../shared/ui/FeedbackMark';
import { SaveSense } from './SaveWord';
import { Pronunciations } from './Pronunciations';
import { FlipCard } from './FlipCard';
import { partLabel } from './partLabel';

function examples(word: Schema['Word'], sense: Schema['Sense'], deep: boolean) {
  const part = word.groups.find(g => g.senses.includes(sense))?.partOfSpeech;
  return (
    <div className="sense-detail">
      <div className="sense-tags">
        {part && <b>{partLabel(part)}</b>}
        {sense.cefr && <b>{sense.cefr}</b>}
      </div>
      <Pronunciations word={word} />
      {deep && sense.definitionEn && <p>{sense.definitionEn}</p>}
      {sense.examples.slice(0, deep ? 2 : 1).map((e, i) => (
        <blockquote key={i}>
          <span lang="en">{e.textEn}</span>
          <br />
          <small>{e.textVi}</small>
        </blockquote>
      ))}
    </div>
  );
}
export function StudyCard({
  block: b,
  deep,
  allowLookup,
  finished,
}: {
  block: Schema['BlockView'];
  deep: boolean;
  allowLookup: boolean;
  finished: boolean;
}) {
  const [back, flip] = useState(finished);
  const [opened, reveal] = useState(finished);
  const [draft, type] = useState('');
  const [writing, hide] = useState(false);
  const [compared, compare] = useState(false);
  const field = useRef<HTMLInputElement>(null);
  const face = useRef<HTMLButtonElement>(null);
  const practice = deep && !finished && !!b.textEn;
  const hidden = writing && !compared;
  const alignment = compared && spelling(draft, b.textEn);
  const detail = allowLookup && b.textEn && b.senseId;
  function check() {
    if (!draft.trim()) return;
    compare(true);
    const range = spelling(draft, b.textEn, true)?.range;
    if (range) {
      field.current?.focus({ preventScroll: true });
      field.current?.setSelectionRange(...range);
    } else face.current?.focus({ preventScroll: true });
  }
  return (
    <div className={'lesson-flashcard' + (practice ? ' expanded' : '')}>
      <FlipCard
        face={face}
        back={back}
        autoFocus={!finished}
        turn={() => {
          reveal(true);
          flip(!back);
        }}
        english={hidden ? '•••' : b.textEn}
        vietnamese={b.textVi}
      />
      {(practice || detail) && (
        <div className="card-notes">
          {practice && (
            <form
              className="recall"
              autoComplete="off"
              onSubmit={e => {
                e.preventDefault();
                check();
              }}
            >
              <label>
                Tự viết lại từ để ghi nhớ
                <InkInput
                  fieldRef={field}
                  placeholder="Gõ thử, không chấm điểm"
                  value={draft}
                  sample={compared ? b.textEn : undefined}
                  onChange={e => type(e.target.value)}
                  onFocus={() => hide(true)}
                  onBlur={() => hide(false)}
                  onKeyDown={e => {
                    if (
                      e.key === 'Enter' &&
                      (e.nativeEvent.isComposing || e.repeat)
                    )
                      e.preventDefault();
                  }}
                />
              </label>
              <div className="recall-tools">
                <small role="status">
                  {!alignment || !draft.trim() ? (
                    'Nhấn Enter để đối chiếu.'
                  ) : alignment.complete ? (
                    <>
                      <FeedbackMark />
                      Khớp với thẻ
                    </>
                  ) : alignment.range ? (
                    'Sửa chỗ đánh dấu'
                  ) : (
                    'Gõ tiếp từ trên thẻ'
                  )}
                </small>
                {compared ? (
                  <button
                    type="button"
                    onClick={() => {
                      type('');
                      compare(false);
                      field.current?.focus();
                    }}
                  >
                    Viết lại
                  </button>
                ) : (
                  <button
                    type="submit"
                    disabled={!draft.trim()}
                  >
                    Đối chiếu
                  </button>
                )}
              </div>
            </form>
          )}
          {opened && detail && b.textEn && b.senseId && (
            <div
              className="sense-note"
              hidden={!back || hidden}
            >
              <SaveSense
                headword={b.textEn}
                senseId={b.senseId}
                details={(word, sense) => examples(word, sense, deep)}
              />
            </div>
          )}
        </div>
      )}
    </div>
  );
}
