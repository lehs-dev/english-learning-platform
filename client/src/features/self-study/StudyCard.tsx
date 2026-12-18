import { useState } from 'react';
import type { Schema } from '../../shared/api/v2';
import { SaveSense } from './SaveWord';
import { Pronunciations } from './Pronunciations';

function examples(word: Schema['Word'], sense: Schema['Sense']) {
  return (
    <div className="sense-detail">
      <Pronunciations word={word} />
      {sense.definitionEn && <p>{sense.definitionEn}</p>}
      {sense.examples.slice(0, 2).map((e, i) => (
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
  const [draft, type] = useState('');
  const [writing, hide] = useState(false);
  const detail = back && allowLookup && b.textEn && b.senseId;
  return (
    <div className={'lesson-flashcard' + (deep && detail ? ' expanded' : '')}>
      <div className="card-stack">
        <button
          type="button"
          className="card-face"
          aria-expanded={back}
          onClick={() => flip(!back)}
          autoFocus={!finished}
        >
          <small>
            {deep ? 'Học sâu' : 'Thẻ từ'} · {back ? 'Mặt sau' : 'Mặt trước'}
          </small>
          <strong lang="en">{writing ? '•••' : b.textEn}</strong>
          {back && <span>{b.textVi}</span>}
          <small>{back ? 'Lật lại' : 'Lật thẻ'} · Space</small>
        </button>
        {deep && !finished && (
          <label>
            Tự viết lại từ để ghi nhớ
            <input
              placeholder="Gõ thử, không chấm điểm"
              autoComplete="off"
              spellCheck={false}
              value={draft}
              onChange={e => type(e.target.value)}
              onFocus={() => hide(true)}
              onBlur={() => hide(false)}
              onKeyDown={e => {
                if (e.key === 'Enter' && !e.nativeEvent.isComposing)
                  e.currentTarget.blur();
              }}
            />
            <small>Nhấn Enter để đối chiếu với thẻ.</small>
          </label>
        )}
      </div>
      {detail && b.textEn && b.senseId && (
        <div className="card-notes">
          <SaveSense
            headword={b.textEn}
            senseId={b.senseId}
            details={deep ? examples : undefined}
          />
        </div>
      )}
    </div>
  );
}
