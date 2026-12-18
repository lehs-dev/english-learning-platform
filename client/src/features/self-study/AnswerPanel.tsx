import { StudyGlyph } from './StudyUI';
import { InkInput, MarkedAnswer } from '../../shared/ui/InkInput';
import { spelling } from '../../shared/formatting/spelling';
import { FeedbackMark } from '../../shared/ui/FeedbackMark';
import { useEffect, useRef, useState, type KeyboardEvent } from 'react';
import type { Schema } from '../../shared/api/v2';
import { diffAnswerWords } from '../../shared/formatting/answerText';
import { WordTokens } from './WordSearch';

type WithoutStamp<T> = T extends unknown ? Omit<T, 'expectedStamp'> : never;
export type StudyAction = WithoutStamp<Schema['ActionInput']>;
type Props = {
  block: Schema['BlockView'];
  mode: Schema['Mode'];
  busy: boolean;
  act: (value: StudyAction) => void;
  test: boolean;
  finished: boolean;
  feedback?: Schema['AttemptReceipt'];
  lookup?: (term: string) => void;
};

// Compare only the two strings disclosed after grading. This never determines correctness.
function Correction({
  answer,
  solution,
}: {
  answer: string;
  solution: string;
}) {
  if (answer.length + solution.length > 900) return null;
  const words = diffAnswerWords(answer, solution, s =>
    s.toLowerCase().replaceAll('.', '').trim().replace(/\s+/g, ' ')
  );
  const removed = words
    .filter(w => w.kind === 'extra')
    .map(w => w.text)
    .join(' ');
  const added = words
    .filter(w => w.kind === 'missing')
    .map(w => w.text)
    .join(' ');
  if (!removed && !added) return null;
  return (
    <div className="correction">
      {removed && <del>{removed}</del>}
      {added && removed && <span>→</span>}
      {added && <ins>{added}</ins>}
    </div>
  );
}

export function AnswerPanel({
  block: b,
  mode,
  busy,
  act,
  test,
  finished,
  feedback,
  lookup,
}: Props) {
  const [value, edit] = useState(b.answerText ?? '');
  const [choice, pick] = useState(b.choiceNo);
  // Only a new server-confirmed answer replaces the current block.
  const [editing, retry] = useState<Schema['BlockView']>();
  const form = useRef<HTMLFormElement>(null);
  const input = useRef<HTMLInputElement>(null);
  const revise = useRef<HTMLButtonElement>(null);
  const submitted = b.done && editing !== b;
  const locked = finished || submitted;
  const quiz = !!b.choices.length;
  const translation = b.kind === 'Translation';
  const en = mode === 'EnVi';
  const prompt = translation
    ? en
      ? b.textEn
      : b.textVi
    : b.kind === 'Typing'
      ? mode === 'Dictation'
        ? null
        : b.textVi
      : b.textEn;
  const show = !test || finished;
  const solution = show ? (feedback?.solution ?? b.solution) : null;
  const sample = quiz
    ? (b.choices.find(c => String(c.choiceNo) === solution)?.label ?? solution)
    : solution;
  const correct = show ? b.isCorrect : null;
  const hint = show ? (feedback?.feedback ?? (!b.done ? b.hint : null)) : null;
  const explanation = show && (b.done || solution) ? b.explanation : null;
  const ready = quiz ? choice != null : !!value.trim();
  const instruction = quiz
    ? 'Chọn một đáp án'
    : translation
      ? en
        ? 'Dịch sang tiếng Việt'
        : 'Dịch sang tiếng Anh'
      : mode === 'Dictation'
        ? 'Nghe rồi gõ lại bằng tiếng Anh'
        : 'Gõ câu tiếng Anh';
  useEffect(() => {
    if (locked) {
      if (!busy && correct === false)
        revise.current?.focus({ preventScroll: true });
      return;
    }
    const root = form.current;
    const focus =
      root?.querySelector<HTMLElement>('input:checked') ??
      root?.querySelector<HTMLElement>('input,textarea');
    focus?.focus({ preventScroll: true });
  }, [locked, correct, busy]);
  // Only select on entry to retry. Fetching a hint must not move the caret.
  useEffect(() => {
    if (!editing || editing !== b || !input.current || !sample) return;
    const range = spelling(input.current.value, sample, true)?.range;
    if (range) input.current.setSelectionRange(...range);
  }, [editing]);
  function handleKeys(e: KeyboardEvent<HTMLFormElement>) {
    if (e.nativeEvent.isComposing || busy || e.altKey || e.metaKey) return;
    if (e.key === 'Enter' && e.repeat) {
      e.preventDefault();
      return;
    }
    if (quiz && !e.ctrlKey && /^[1-9]$/.test(e.key)) {
      const index = Number(e.key) - 1;
      const option = b.choices[index];
      if (option) {
        e.preventDefault();
        pick(option.choiceNo);
        form.current?.querySelectorAll('input')[index]?.focus();
      }
    }
    if (e.key === 'Enter' && translation && e.ctrlKey) {
      e.preventDefault();
      form.current?.requestSubmit();
    }
  }
  return (
    <div
      className={
        'answer-panel ' +
        (translation ? 'translation' : quiz ? 'question' : 'typing')
      }
    >
      <div className="prompt">
        <strong>
          {!quiz && !translation && <StudyGlyph kind="Typing" />}
          {instruction}
        </strong>
        {prompt && (
          <h2 lang={en || quiz ? 'en' : 'vi'}>
            {en && lookup ? (
              <WordTokens
                text={prompt}
                lookup={lookup}
              />
            ) : (
              prompt
            )}
          </h2>
        )}
        {quiz && b.textVi && <p>{b.textVi}</p>}
      </div>
      {!locked ? (
        <form
          ref={form}
          autoComplete="off"
          onKeyDown={handleKeys}
          onSubmit={e => {
            e.preventDefault();
            if (!ready || busy) return;
            if (quiz && choice != null)
              act({ kind: 'Answer', blockId: b.blockId, choiceNo: choice });
            else if (!quiz)
              act({
                kind: 'Answer',
                blockId: b.blockId,
                answerText: value.trim(),
              });
          }}
        >
          {quiz ? (
            <div className="choice-grid">
              {b.choices.map((c, i) => (
                <label
                  className="option"
                  key={c.choiceNo}
                >
                  <input
                    type="radio"
                    name="choice"
                    value={c.choiceNo}
                    checked={choice === c.choiceNo}
                    disabled={busy}
                    onChange={() => pick(c.choiceNo)}
                  />
                  <kbd>{i + 1}</kbd>
                  {c.label}
                </label>
              ))}
            </div>
          ) : (
            <label className="write-answer">
              <span>Câu trả lời</span>
              {translation ? (
                <textarea
                  name="answer"
                  rows={4}
                  value={value}
                  lang={en ? 'vi' : 'en'}
                  placeholder={
                    en
                      ? 'Viết bản dịch tiếng Việt…'
                      : 'Viết bản dịch tiếng Anh…'
                  }
                  onChange={e => edit(e.target.value)}
                  readOnly={busy}
                  spellCheck={false}
                  required
                />
              ) : (
                <InkInput
                  fieldRef={input}
                  name="answer"
                  sample={sample}
                  aria-label="Câu trả lời"
                  value={value}
                  readOnly={busy}
                  onChange={e => edit(e.target.value)}
                  required
                  placeholder={
                    mode === 'Dictation'
                      ? 'Gõ những gì bạn nghe được…'
                      : 'Gõ tiếng Anh tại đây…'
                  }
                  onKeyDown={e => {
                    if (e.key === 'Enter' && e.nativeEvent.isComposing)
                      e.preventDefault();
                  }}
                />
              )}
            </label>
          )}
          <div className="input-notes">
            {!quiz && !translation && (
              <span className="typing-notes">
                {sample
                  ? 'Đối chiếu với mẫu'
                  : (value.trim() ? value.trim().split(/\s+/).length : 0) +
                    ' từ'}
              </span>
            )}
            {translation && (
              <span>
                {value.trim() ? value.trim().split(/\s+/).length : 0} từ ·{' '}
                {value.length} ký tự
              </span>
            )}
            <small>
              {quiz ? (
                'Phím số để chọn · Enter để nộp'
              ) : translation ? (
                'Enter xuống dòng · Ctrl + Enter để nộp'
              ) : (
                <>
                  <kbd>Enter</kbd> để nộp
                </>
              )}
            </small>
          </div>
          <div className="bar answer-tools">
            {!test && !b.done && (
              <>
                <button
                  type="button"
                  disabled={busy}
                  onClick={() => act({ kind: 'Hint', blockId: b.blockId })}
                >
                  Gợi ý
                </button>
                <button
                  type="button"
                  disabled={busy}
                  onClick={() => act({ kind: 'Reveal', blockId: b.blockId })}
                >
                  Xem lời giải
                </button>
              </>
            )}
            <button
              className="primary"
              disabled={busy || !ready}
            >
              Nộp câu
            </button>
          </div>
        </form>
      ) : quiz ? (
        <div className="choice-grid">
          {b.choices.map((c, i) => (
            <div
              className="choice-result"
              data-picked={b.choiceNo === c.choiceNo}
              key={c.choiceNo}
            >
              <kbd>{i + 1}</kbd>
              {c.label}
              {c.choiceNo === b.choiceNo ? ' · Đã chọn' : ''}
            </div>
          ))}
        </div>
      ) : (
        b.answerText && (
          <div className="submitted-line">
            <small>Đã nộp</small>
            <p>
              {lookup && !en && correct ? (
                <WordTokens
                  text={b.answerText}
                  lookup={lookup}
                />
              ) : b.kind === 'Typing' && correct === false && sample ? (
                <MarkedAnswer
                  text={b.answerText}
                  sample={sample}
                />
              ) : (
                b.answerText
              )}
            </p>
          </div>
        )
      )}
      <div aria-live="polite">
        {locked && b.done && (
          <div
            className={
              correct == null
                ? 'answer-sent'
                : correct
                  ? 'answer-good'
                  : 'answer-retry'
            }
          >
            <strong>
              {correct != null && <FeedbackMark correct={correct} />}
              {correct == null
                ? 'Đã nộp câu'
                : correct
                  ? 'Chính xác!'
                  : translation
                    ? 'Bản dịch chưa khớp đáp án mẫu.'
                    : 'Chưa đúng.'}
            </strong>
            {!show && ' Xem kết quả sau khi hoàn thành.'}
            {correct === false && sample && (
              <>
                <p>Đáp án mẫu · {sample}</p>
                {b.kind === 'Typing' && b.answerText && (
                  <Correction
                    answer={b.answerText}
                    solution={sample}
                  />
                )}
              </>
            )}
            {explanation && <p>{explanation}</p>}
          </div>
        )}
        {hint && <p className="answer-tip">{hint}</p>}
        {!locked && sample && <p className="answer-tip">Mẫu · {sample}</p>}
      </div>
      {submitted && !finished && !test && correct === false && (
        <button
          className="revise-answer"
          ref={revise}
          disabled={busy}
          onKeyDown={e => {
            if (e.key === 'Enter' && e.repeat) e.preventDefault();
          }}
          onClick={() => retry(b)}
        >
          Sửa câu trả lời
        </button>
      )}
    </div>
  );
}
