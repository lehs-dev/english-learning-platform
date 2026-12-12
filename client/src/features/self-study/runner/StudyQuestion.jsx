import { useEffect, useState } from 'react';
import { diffAnswerWords } from '../../../shared/formatting/answerText.ts';
import { Recorder } from '../Recorder.jsx';
import { Button } from '../StudyControls.jsx';
import { TextAnswer } from './TextAnswer.jsx';

export function StudyQuestion({
  activity,
  ctx,
  practice,
  audio,
  saveWord,
  errorView,
}) {
  const { data, openDictionary } = ctx;
  const { session, item, graded, busy, next, command, pause, cancelTest } =
    practice;
  const { speechRequired, audioBlocked, rate, setRate, player, available } =
    audio;
  const { result } = session;
  const title = session.title ?? activity.title;
  const [flip, setFlip] = useState(false);
  const [hintOpen, setHintOpen] = useState(false);
  const videoTest = activity.module === 'Video';
  const writtenAnswer = item.type === 'text';
  const typing = activity.module === 'Typing';
  const expected = item.type === 'choice' ? item.correct : item.accepted?.[0];
  const submitLabel = graded
    ? 'Tiếp tục →'
    : session.intent === 'Test'
      ? result.answered === result.totalItems - 1
        ? 'Nộp bài'
        : 'Tiếp tục →'
      : 'Kiểm tra';
  const usedHint = Boolean(session.hints[item.id]);
  const hintVisible = usedHint && hintOpen;
  const canShowHint =
    (!speechRequired || videoTest) && session.intent !== 'Test';
  const showCard =
    (item.type === 'confirm' || item.type === 'rating') && item.back;

  useEffect(() => {
    setFlip(false);
    setHintOpen(false);
  }, [session.id, item.id]);

  function submit(value, skip = false) {
    if (graded || busy || (audioBlocked && !skip)) return;
    return command(session.intent === 'Test' ? 'answer-next' : 'answer', {
      itemId: item.id,
      value,
      skip,
    });
  }

  async function toggleHint() {
    if (usedHint) {
      setHintOpen(visible => !visible);
      return;
    }
    const response = await command('hint', { itemId: item.id });
    if (response?.session.hints[item.id]) setHintOpen(true);
  }

  const questionAndAnswer = (
    <>
      <div
        className="study-prompt"
        key={item.id}
      >
        <h3>{item.prompt}</h3>
        {item.ipa && <p>{item.ipa}</p>}
        {available &&
          (activity.mode !== 'translate' ||
            (session.intent !== 'Test' && (hintVisible || graded))) && (
            <div className="study-actions">
              {player}
              <label className="study-rate">
                Tốc độ{' '}
                <select
                  value={rate}
                  onChange={event => setRate(Number(event.target.value))}
                >
                  <option value={0.75}>0.75×</option>
                  <option value={1}>1×</option>
                  <option value={1.25}>1.25×</option>
                </select>
              </label>
            </div>
          )}
        {showCard && (
          <button
            className="study-flash"
            onClick={() => setFlip(!flip)}
          >
            {flip ? item.back : 'Chạm để lật thẻ'}
            <small>{flip ? item.translation : 'Nhớ nghĩa trước khi lật'}</small>
          </button>
        )}
        {item.record && (
          <Recorder
            key={item.id}
            Button={Button}
          />
        )}
      </div>
      {audioBlocked && !graded && (
        <div className="study-actions">
          <p role="status">Hãy nghe mẫu trước khi trả lời.</p>
          <Button
            disabled={busy}
            onClick={() => submit('', true)}
          >
            Bỏ qua
          </Button>
        </div>
      )}
      {(!audioBlocked || graded) && item.type === 'text' && (
        <TextAnswer
          {...{
            practice,
            submitLabel,
            submit,
            typing,
            expected,
            canShowHint,
            hintVisible,
            toggleHint,
          }}
        />
      )}
    </>
  );

  return (
    <section className="study-card study-runner">
      <SessionProgress
        {...{ session, busy, title, writtenAnswer }}
        onMove={index => command('move', { index })}
      />
      {writtenAnswer ? (
        <div className="study-typing-stage">{questionAndAnswer}</div>
      ) : (
        questionAndAnswer
      )}
      {(!audioBlocked || graded) && item.type === 'choice' && (
        <ChoiceAnswer {...{ practice, submitLabel, submit }} />
      )}
      {item.type === 'confirm' && (
        <Button
          primary
          disabled={busy || (showCard && !flip && !graded)}
          onClick={() => (graded ? next() : submit('confirmed'))}
        >
          {graded ? 'Tiếp tục →' : 'Đã học / đã luyện'}
        </Button>
      )}
      {item.type === 'rating' && (
        <RatingAnswer {...{ graded, busy, flip, next, submit }} />
      )}
      {item.word && session.intent !== 'Test' && (
        <div className="study-actions">
          <Button onClick={() => openDictionary(item.word)}>Tra từ</Button>
          <Button
            onClick={saveWord}
            disabled={data.saved.includes(item.word)}
          >
            {data.saved.includes(item.word) ? '✓ Đã lưu' : '☆ Lưu từ'}
          </Button>
        </div>
      )}
      {graded && session.intent !== 'Test' && (
        <AnswerFeedback
          answer={graded}
          {...{ item, expected, data }}
        />
      )}
      {errorView}
      <div className="study-bottom">
        <Button
          disabled={busy}
          onClick={pause}
        >
          ← Tạm dừng
        </Button>
        {videoTest && session.intent === 'Test' && (
          <Button
            disabled={busy}
            onClick={() => cancelTest(session)}
          >
            Hủy bài kiểm tra
          </Button>
        )}
        <Button
          disabled={busy || session.index === 0}
          onClick={() => command('move', { index: session.index - 1 })}
        >
          Câu trước
        </Button>
      </div>
    </section>
  );
}

function SessionProgress({ session, busy, title, writtenAnswer, onMove }) {
  const { result } = session;
  return (
    <>
      <div className="study-between">
        <div>
          {!writtenAnswer && <span className="study-kicker">{title}</span>}
          <h2>
            Câu {session.index + 1}/{session.items.length}
          </h2>
        </div>
        <span className="study-tag">
          {result.answered}/{result.totalItems} đã làm
          {result.percent !== null ? ' · ' + result.earned + ' điểm' : ''}
        </span>
      </div>
      <div
        className="study-progress"
        role="progressbar"
        aria-label="Câu đã làm"
        aria-valuenow={result.answered}
        aria-valuemax={result.totalItems}
      >
        <i
          style={{ width: (result.answered / result.totalItems) * 100 + '%' }}
        />
      </div>
      <div
        className="study-index"
        role="group"
        aria-label="Chọn câu"
      >
        {session.items.map((question, index) => (
          <button
            key={question.id}
            aria-label={'Câu ' + (index + 1)}
            aria-current={index === session.index ? 'step' : undefined}
            className={
              (index === session.index ? 'current ' : '') +
              (session.answers[question.id] ? 'answered' : '')
            }
            disabled={busy}
            onClick={() => onMove(index)}
          >
            {index + 1}
          </button>
        ))}
      </div>
    </>
  );
}

function ChoiceAnswer({ practice, submitLabel, submit }) {
  const { session, item, graded, answer, busy, next, draft } = practice;
  return (
    <>
      <div className="study-choices">
        {item.options.map(o => (
          <button
            key={o}
            aria-pressed={(graded?.value ?? answer) === o}
            className={
              (graded && session.intent !== 'Test' && o === item.correct
                ? 'good '
                : '') +
              (graded &&
              session.intent !== 'Test' &&
              o === graded.value &&
              o !== item.correct
                ? 'bad '
                : '') +
              (!graded && answer === o ? 'chosen' : '')
            }
            disabled={!!graded}
            onClick={() => draft(o)}
          >
            {o}
          </button>
        ))}
      </div>
      <div className="study-actions">
        {!graded && (
          <Button
            disabled={busy}
            onClick={() => submit('', true)}
          >
            Bỏ qua
          </Button>
        )}
        <Button
          primary
          disabled={busy || (!graded && !answer)}
          onClick={() => (graded ? next() : submit(answer))}
        >
          {submitLabel}
        </Button>
      </div>
    </>
  );
}

function RatingAnswer({ graded, busy, flip, next, submit }) {
  return (
    <>
      <p className="muted">Tự đánh giá mức độ nhớ; không phải điểm thi.</p>
      <div className="study-actions">
        {graded ? (
          <Button
            primary
            disabled={busy}
            onClick={next}
          >
            Tiếp tục →
          </Button>
        ) : (
          [
            ['Again', 'Quên · 10 phút'],
            ['Hard', 'Khó'],
            ['Good', 'Nhớ'],
            ['Easy', 'Dễ'],
          ].map(([value, label]) => (
            <Button
              key={value}
              disabled={busy || !flip}
              onClick={() => submit(value)}
            >
              {label}
            </Button>
          ))
        )}
      </div>
    </>
  );
}

function AnswerFeedback({ answer, item, expected, data }) {
  const tone = answer.correct
    ? 'good'
    : answer.correct === false && !answer.skipped
      ? 'bad'
      : 'neutral';
  const label = answer.skipped
    ? 'Đã bỏ qua'
    : answer.correct === null
      ? 'Đã ghi nhận'
      : answer.correct
        ? 'Chính xác!'
        : 'Chưa khớp đáp án';
  return (
    <div
      className={`study-feedback ${tone}`}
      role="status"
    >
      <b>
        {label}
        {answer.assisted && ' · Có hỗ trợ'}
      </b>
      {answer.assisted && <p>Bạn đã xem đáp án nên câu này được 0 điểm.</p>}
      {expected && <p>Đáp án: {expected}</p>}
      {item.type === 'text' &&
        answer.correct === false &&
        answer.value &&
        expected && (
          <div className="study-diff">
            {diffAnswerWords(answer.value, expected).map((part, index) => (
              <span
                key={index}
                className={part.kind}
              >
                {part.text}
              </span>
            ))}
          </div>
        )}
      {item.translation && <p>{item.translation}</p>}
      {item.explanation && <small>{item.explanation}</small>}
      {item.type === 'rating' && (
        <p>Lần ôn tiếp: {data.srs?.[item.word]?.due || '—'}</p>
      )}
    </div>
  );
}
