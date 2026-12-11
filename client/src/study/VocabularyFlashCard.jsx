import React, { useEffect, useId, useState } from 'react';

const ratings = [
  ['Again', 'Chưa nhớ'],
  ['Hard', 'Hơi khó'],
  ['Good', 'Đã nhớ'],
  ['Easy', 'Rất dễ'],
];

export function FlashCardRound({ title, label, word, item, session, graded, busy, audio, saved, onSave, onMark, onContinue, onDefer, onPause, error }) {
  const [direction, setDirection] = useState('en');
  const [revealed, setRevealed] = useState(null);
  const flipped = revealed === item.id;
  const review = item.type === 'rating';
  const frontId = useId();
  const backId = useId();
  const english = item.word || item.prompt;
  const meaning = item.back || word?.vi;
  const reverse = direction === 'vi';
  const first = reverse ? meaning : english;
  const second = reverse ? english : meaning;
  const ipa = word?.ipaUS || item.ipa || word?.ipa;
  const type = word?.type;
  const progress = session.result;
  const canDefer = session.items.some(candidate => candidate.id !== item.id && !session.answers[candidate.id]);

  function flip() {
    setRevealed(flipped ? null : item.id);
  }

  useEffect(() => {
    function handleKey(event) {
      if (event.defaultPrevented || event.repeat || event.ctrlKey || event.altKey || event.metaKey ||
          document.querySelector('[aria-modal="true"]')) return;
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

  return <section className="vocab-round" aria-label="Phiên flashcard">
    <header className="vocab-round-header">
      <button className="btn vocab-round-exit" type="button" disabled={busy} onClick={onPause}>← Tạm dừng</button>
      <div className="vocab-round-title"><h1>{title}</h1><small>{label}</small></div>
      <div className="vocab-round-progress">
        <span><b>{progress.answered}/{progress.totalItems}</b> {review ? 'thẻ đã ôn' : 'thẻ đã học'}</span>
        <progress value={progress.answered} max={progress.totalItems} aria-label="Tiến độ flashcard"/>
      </div>
    </header>
    <div className="vocab-round-tools">
      <label htmlFor={frontId + '-direction'}>Chiều lật thẻ</label>
      <select id={frontId + '-direction'} value={direction} onChange={event => {
        setDirection(event.target.value);
        setRevealed(null);
      }}>
        <option value="en">Anh → Việt</option><option value="vi">Việt → Anh</option>
      </select>
      {(!reverse || flipped) && audio}
      <button type="button" className="btn" disabled={saved || busy} onClick={onSave}>
        {saved ? '✓ Đã lưu' : '☆ Lưu từ'}
      </button>
    </div>
    <div className="vocab-flip-stage" key={item.id}>
      <button type="button" className={'vocab-flip' + (flipped ? ' is-flipped' : '')}
        aria-label={flipped ? 'Lật lại thẻ' : 'Hiện đáp án'} aria-describedby={flipped ? backId : frontId}
        onClick={flip}>
        <span className="vocab-flip-inner">
          <span className="vocab-flip-face vocab-flip-front" aria-hidden={flipped}>
            <span className="vocab-card-step">Thẻ {session.index + 1} / {progress.totalItems}</span>
            <strong id={frontId} lang={reverse ? 'vi' : 'en'}>{first}</strong>
            {!reverse && ipa && <span className="vocab-card-ipa">{ipa}</span>}
            <span className="vocab-flip-hint">Hiện đáp án <kbd>Space</kbd></span>
          </span>
          <span className="vocab-flip-face vocab-flip-back" aria-hidden={!flipped}>
            <span className="vocab-card-step">{first}</span>
            <strong id={backId} lang={reverse ? 'en' : 'vi'}>{second}</strong>
            {(type || ipa) && <span className="vocab-card-ipa">{[type, ipa].filter(Boolean).join(' · ')}</span>}
            {word?.example && <span className="vocab-card-example" lang="en">{word.example}
              {word.trans && <small lang="vi">{word.trans}</small>}
            </span>}
            <span className="vocab-flip-hint">Lật lại <kbd>Space</kbd></span>
          </span>
        </span>
      </button>
    </div>
    <footer className="vocab-round-actions">
      {graded ? <button type="button" className="btn study-primary" disabled={busy} onClick={onContinue}>Tiếp tục</button>
        : flipped && review ? <div className="vocab-ratings" role="group" aria-label="Mức độ nhớ">
          {ratings.map(([value, text], index) => <button type="button" className="btn" disabled={!flipped || busy}
            key={value} onClick={() => onMark(value)}><kbd>{index + 1}</kbd> {text}</button>)}
        </div> : <div className="vocab-round-choices">
          <button type="button" className={flipped ? 'btn study-primary' : 'btn'} disabled={busy}
            onClick={() => onMark(review ? 'Easy' : 'confirmed')}>{flipped ? '✓ Đã học từ này' : '✓ Biết rồi'}</button>
          {canDefer && <button type="button" className="btn" disabled={busy} onClick={onDefer}>Để thẻ này sau</button>}
        </div>}
      {error}
    </footer>
  </section>;
}
