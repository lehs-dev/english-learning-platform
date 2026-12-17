import React, { useEffect, useId, useRef, useState } from 'react';

const ratings = [
  ['Again', 'Chưa nhớ'],
  ['Hard', 'Hơi khó'],
  ['Good', 'Đã nhớ'],
  ['Easy', 'Rất dễ'],
];

export function FlashCardRound({
  title,
  label,
  word,
  item,
  session,
  graded,
  busy,
  audio,
  saved,
  onSave,
  onMark,
  onContinue,
  onDefer,
  onPause,
  error,
}) {
  const [direction, setDirection] = useState('en');
  const [revealed, setRevealed] = useState(null);
  const flipped = revealed === item.id;
  const review = item.type === 'rating';
  const frontId = useId();
  const backId = useId();
  const frontButton = useRef(null);
  const backButton = useRef(null);
  const english = item.word || item.prompt;
  const meaning = item.back || word?.vi;
  const reverse = direction === 'vi';
  const first = reverse ? meaning : english;
  const second = reverse ? english : meaning;
  const ipa = word?.ipaUS || item.ipa || word?.ipa;
  const type = word?.type;
  const progress = session.result;

  function flip() {
    const from = flipped ? backButton : frontButton;
    const to = flipped ? frontButton : backButton;
    const moveFocus = document.activeElement === from.current;
    setRevealed(flipped ? null : item.id);
    if (moveFocus)
      requestAnimationFrame(() => to.current?.focus({ preventScroll: true }));
  }

  useEffect(() => {
    function handleKey(event) {
      if (
        event.defaultPrevented ||
        event.repeat ||
        event.ctrlKey ||
        event.altKey ||
        event.metaKey ||
        document.querySelector('[aria-modal="true"]')
      )
        return;
      const target = event.target instanceof Element ? event.target : null;
      if (target?.closest('input,select,textarea,[contenteditable]')) return;
      if (event.code === 'Space' && !target?.closest('button,a')) {
        event.preventDefault();
        flip();
      }
      const rating = ratings[Number(event.key) - 1];
      if (review && flipped && !graded && !busy && rating) {
        event.preventDefault();
        onMark(rating[0]);
      }
    }
    document.addEventListener('keydown', handleKey);
    return () => document.removeEventListener('keydown', handleKey);
  });

  return (
    <section
      className="vocab-round"
      aria-label="Phiên flashcard"
    >
      <header className="vocab-round-header">
        <button
          className="btn vocab-round-exit"
          type="button"
          disabled={busy}
          onClick={onPause}
        >
          ← Tạm dừng
        </button>
        <div className="vocab-round-title">
          <h1>{title}</h1>
          <small>{label}</small>
        </div>
        <div className="vocab-round-progress">
          <span>
            <b>
              {progress.answered}/{progress.totalItems}
            </b>{' '}
            {review ? 'thẻ đã ôn' : 'thẻ đã học'}
          </span>
          <progress
            value={progress.answered}
            max={progress.totalItems}
            aria-label="Tiến độ flashcard"
          />
        </div>
      </header>
      <div className="vocab-round-tools">
        <div
          className="vocab-direction-control"
          role="group"
          aria-label="Chiều lật thẻ"
        >
          <span>Chiều học</span>
          <button
            type="button"
            className={direction === 'en' ? 'is-selected' : ''}
            aria-pressed={direction === 'en'}
            onClick={() => {
              setDirection('en');
              setRevealed(null);
            }}
          >
            Anh → Việt
          </button>
          <button
            type="button"
            className={direction === 'vi' ? 'is-selected' : ''}
            aria-pressed={direction === 'vi'}
            onClick={() => {
              setDirection('vi');
              setRevealed(null);
            }}
          >
            Việt → Anh
          </button>
        </div>
        <button
          type="button"
          className="btn vocab-save-action"
          disabled={saved || busy}
          onClick={onSave}
        >
          <span aria-hidden="true">{saved ? '✓' : '☆'}</span>
          {saved ? 'Đã lưu' : 'Lưu từ'}
        </button>
      </div>
      <div
        className="vocab-flip-stage"
        key={item.id}
      >
        <div
          className={'vocab-flip' + (flipped ? ' is-flipped' : '')}
          onClick={event => {
            if (
              event.target instanceof Element &&
              !event.target.closest('button')
            )
              flip();
          }}
        >
          <span className="vocab-flip-inner">
            <span
              className="vocab-flip-face vocab-flip-front"
              aria-hidden={flipped}
              inert={flipped ? '' : undefined}
            >
              <span className="vocab-card-step">
                Thẻ {session.index + 1} / {progress.totalItems}
              </span>
              <span className="vocab-card-word">
                <strong
                  id={frontId}
                  lang={reverse ? 'vi' : 'en'}
                >
                  {first}
                </strong>
                {!reverse && audio}
              </span>
              {!reverse && ipa && <span className="vocab-card-ipa">{ipa}</span>}
              <button
                type="button"
                className="vocab-flip-hint"
                aria-label="Hiện đáp án"
                aria-describedby={frontId}
                ref={frontButton}
                disabled={flipped}
                onClick={flip}
              >
                Hiện đáp án <kbd>Space</kbd>
              </button>
            </span>
            <span
              className="vocab-flip-face vocab-flip-back"
              aria-hidden={!flipped}
              inert={flipped ? undefined : ''}
            >
              <span className="vocab-card-word">
                <span
                  className="vocab-card-step"
                  lang={reverse ? 'vi' : 'en'}
                >
                  {first}
                </span>
                {!reverse && audio}
              </span>
              <span className="vocab-card-word">
                <strong
                  id={backId}
                  lang={reverse ? 'en' : 'vi'}
                >
                  {second}
                </strong>
                {reverse && audio}
              </span>
              {(type || ipa) && (
                <span className="vocab-card-ipa">
                  {[type, ipa].filter(Boolean).join(' · ')}
                </span>
              )}
              {word?.example && (
                <span
                  className="vocab-card-example"
                  lang="en"
                >
                  {word.example}
                  {word.trans && <small lang="vi">{word.trans}</small>}
                </span>
              )}
              <button
                type="button"
                className="vocab-flip-hint"
                aria-label="Lật lại thẻ"
                aria-describedby={backId}
                ref={backButton}
                disabled={!flipped}
                onClick={flip}
              >
                Lật lại <kbd>Space</kbd>
              </button>
            </span>
          </span>
        </div>
      </div>
      <footer className="vocab-round-actions">
        {graded ? (
          <button
            type="button"
            className="btn study-primary"
            disabled={busy}
            onClick={onContinue}
          >
            Tiếp tục
          </button>
        ) : flipped && review ? (
          <div
            className="vocab-ratings"
            role="group"
            aria-label="Mức độ nhớ"
          >
            {ratings.map(([value, text], index) => (
              <button
                type="button"
                className="btn"
                disabled={!flipped || busy}
                key={value}
                onClick={() => onMark(value)}
              >
                <kbd>{index + 1}</kbd> {text}
              </button>
            ))}
          </div>
        ) : (
          <div className="vocab-round-choices">
            <button
              type="button"
              className={flipped ? 'btn study-primary' : 'btn'}
              disabled={busy}
              onClick={() => onMark(review ? 'Easy' : 'confirmed')}
            >
              {flipped ? '✓ Đã học từ này' : '✓ Biết rồi'}
            </button>
            {onDefer && (
              <button
                type="button"
                className="btn"
                disabled={busy}
                onClick={onDefer}
              >
                Để thẻ này sau
              </button>
            )}
          </div>
        )}
        {error}
      </footer>
    </section>
  );
}
