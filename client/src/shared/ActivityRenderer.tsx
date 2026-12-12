import { useState } from 'react';
import type { FormEvent } from 'react';
import type { ActivityAnswer } from './types/ActivityRenderer/ActivityAnswer';
import type { ActivityResult } from './types/ActivityRenderer/ActivityResult';
import type { ActivityView } from './types/ActivityRenderer/ActivityView';
import type { AnswerDraft } from './types/ActivityRenderer/AnswerDraft';
import type { QuizAttempt } from './types/ActivityRenderer/QuizAttempt';
import type { QuizReview } from './types/ActivityRenderer/QuizReview';

export type { ActivityAnswer } from './types/ActivityRenderer/ActivityAnswer';
export type { ActivityResult } from './types/ActivityRenderer/ActivityResult';
export type { ActivityView } from './types/ActivityRenderer/ActivityView';
export type { QuizQuestion } from './types/ActivityRenderer/QuizQuestion';
export type { QuizReview } from './types/ActivityRenderer/QuizReview';

export function QuizReviewList({ review }: { review: QuizReview[] }) {
  return (
    <ol>
      {review.map((row, index) => (
        <li key={index}>
          <strong>
            {row.prompt} · {row.correct ? 'Đúng' : 'Chưa đúng'}
          </strong>
          <p className="breakable">Bạn chọn · {row.submitted}</p>
          <p className="breakable">Đáp án · {row.reference}</p>
          {row.explanation && (
            <p
              className="breakable quiz-answer-explanation"
              style={{ whiteSpace: 'pre-wrap' }}
            >
              <strong>Giải thích đáp án</strong> ·{' '}
              <span>{row.explanation}</span>
            </p>
          )}
        </li>
      ))}
    </ol>
  );
}

export function QuizAttemptHistory({ attempts }: { attempts: QuizAttempt[] }) {
  if (!attempts.length) return null;
  return (
    <details>
      <summary>Lịch sử làm trắc nghiệm ({attempts.length} lượt)</summary>
      {attempts.map(attempt => (
        <details key={attempt.submissionId}>
          <summary>
            Lượt {attempt.attemptNumber} · {attempt.earnedPoints}/
            {attempt.maxPoints} câu đúng ·{' '}
            {new Date(attempt.occurredAt).toLocaleString('vi-VN', {
              timeZone: 'Asia/Ho_Chi_Minh',
            })}
          </summary>
          {attempt.quizReview && <QuizReviewList review={attempt.quizReview} />}
        </details>
      ))}
    </details>
  );
}

export function QuestionAudio({ src }: { src: string }) {
  const [unavailable, setUnavailable] = useState(false);
  return unavailable ? (
    <p role="alert">Âm thanh câu hỏi hiện không sẵn sàng.</p>
  ) : (
    <audio
      controls
      preload="none"
      src={src}
      aria-label="Âm thanh câu hỏi"
      onError={() => setUnavailable(true)}
    />
  );
}
function loadAnswerDraft(key?: string): AnswerDraft {
  try {
    return key ? JSON.parse(sessionStorage.getItem(key) || '{}') : {};
  } catch {
    return {};
  }
}
function saveAnswerDraft(key: string | undefined, draft: AnswerDraft | null) {
  if (!key) return;
  try {
    if (draft) sessionStorage.setItem(key, JSON.stringify(draft));
    else sessionStorage.removeItem(key);
  } catch {
    /* storage may be blocked by browser settings */
  }
}

export function ActivityRenderer({
  activity,
  onSubmit,
  locked = false,
  scoreCapped = false,
  previousResult,
  questionAudioUrl,
  draftKey,
  repeatableQuiz = false,
}: {
  activity: ActivityView;
  onSubmit?: (
    exerciseId: string,
    answer: ActivityAnswer
  ) => Promise<ActivityResult>;
  locked?: boolean;
  scoreCapped?: boolean;
  previousResult?: ActivityResult;
  questionAudioUrl?: (questionId: string) => string;
  draftKey?: string;
  repeatableQuiz?: boolean;
}) {
  const [draft, setDraft] = useState(() => loadAnswerDraft(draftKey));
  const { selected = [], answers = [], text = '', quizSelection = {} } = draft;
  const [edited, setEdited] = useState(
    () => repeatableQuiz && Object.keys(quizSelection).length > 0
  );
  const [result, setResult] = useState<ActivityResult | null>(null);
  const [error, setError] = useState('');
  const [pending, setPending] = useState(false);
  if (
    activity.type === 'instruction' &&
    activity.schemaVersion === 'instruction/1' &&
    !activity.error
  )
    return (
      <p
        className="breakable"
        style={{ whiteSpace: 'pre-wrap' }}
      >
        {activity.text}
      </p>
    );
  if (
    activity.error ||
    !activity.exerciseId ||
    activity.evaluatorVersion !== activity.schemaVersion ||
    !['mcq/1', 'fill-blank/1', 'typing/1', 'typing/2', 'quiz/1'].includes(
      activity.schemaVersion
    ) ||
    activity.schemaVersion.split('/')[0] !== activity.type
  )
    return <p role="alert">{activity.error ?? 'Block chưa được hỗ trợ.'}</p>;
  if (
    (activity.type === 'mcq' &&
      (!activity.options || activity.options.length < 2)) ||
    (activity.type === 'fill-blank' &&
      (!activity.blankCount || activity.blankCount < 1)) ||
    (activity.type === 'quiz' && !activity.questions?.length)
  )
    return <p role="alert">Block không hợp lệ.</p>;
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (
      pending ||
      locked ||
      quizFinished ||
      !valid ||
      !onSubmit ||
      !activity.exerciseId
    )
      return;
    setPending(true);
    setError('');
    setResult(null);
    const answer: ActivityAnswer =
      activity.type === 'quiz'
        ? {
            selectedOptionIds: activity.questions!.map(
              question => quizSelection[question.id]
            ),
          }
        : activity.type === 'mcq'
          ? { selectedOptionIds: selected }
          : activity.type === 'fill-blank'
            ? {
                answers: Array.from(
                  { length: activity.blankCount ?? 0 },
                  (_, i) => answers[i] ?? ''
                ),
              }
            : { text };
    try {
      setResult(await onSubmit(activity.exerciseId, answer));
      saveAnswerDraft(draftKey, null);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Không thể chấm câu trả lời.');
    } finally {
      setPending(false);
    }
  };
  function change(next: AnswerDraft) {
    const updated = { ...draft, ...next };
    setDraft(updated);
    saveAnswerDraft(draftKey, updated);
    setResult(null);
    setError('');
    setEdited(true);
  }
  const displayed = result ?? (edited ? null : previousResult);
  const quizFinished = repeatableQuiz && displayed?.quizReview;
  const valid =
    activity.type === 'mcq'
      ? selected.length > 0
      : activity.type === 'fill-blank'
        ? Array.from({ length: activity.blankCount ?? 0 }, (_, i) =>
            answers[i]?.trim()
          ).every(Boolean)
        : activity.type === 'quiz'
          ? activity.questions!.every(question => quizSelection[question.id])
          : !!text.trim();
  return (
    <form onSubmit={submit}>
      <p
        className="breakable"
        style={{ whiteSpace: 'pre-wrap' }}
      >
        {activity.text}
      </p>
      {activity.type === 'quiz' ? (
        !quizFinished &&
        activity.questions!.map((question, index) => (
          <fieldset
            className="lesson-quiz-question"
            key={question.id}
            disabled={pending || locked}
          >
            <legend>
              Câu {index + 1} · {question.prompt}
            </legend>
            {question.passage && (
              <p
                className="breakable"
                style={{ whiteSpace: 'pre-wrap' }}
              >
                {question.passage}
              </p>
            )}
            {question.hasAudio && questionAudioUrl && (
              <QuestionAudio src={questionAudioUrl(question.id)} />
            )}
            {question.options.map((option, optionIndex) => (
              <label key={option.id}>
                <input
                  type="radio"
                  name={`${activity.exerciseId}-${question.id}`}
                  checked={quizSelection[question.id] === option.id}
                  onChange={() => {
                    change({
                      quizSelection: {
                        ...quizSelection,
                        [question.id]: option.id,
                      },
                    });
                  }}
                />
                <span>
                  {String.fromCharCode(65 + optionIndex)}. {option.text}
                </span>
              </label>
            ))}
          </fieldset>
        ))
      ) : (
        <fieldset disabled={pending || locked}>
          <legend>
            {activity.type === 'mcq'
              ? 'Chọn đáp án'
              : activity.type === 'fill-blank'
                ? 'Điền từ còn thiếu'
                : 'Viết câu trả lời'}
          </legend>
          {activity.type === 'mcq' &&
            activity.options?.map(o => (
              <label key={o.id}>
                <input
                  type="checkbox"
                  checked={selected.includes(o.id)}
                  onChange={e =>
                    change({
                      selected: e.target.checked
                        ? [...selected, o.id]
                        : selected.filter(id => id !== o.id),
                    })
                  }
                />{' '}
                {o.text}
              </label>
            ))}
          {activity.type === 'fill-blank' &&
            Array.from({ length: activity.blankCount ?? 0 }, (_, i) => (
              <label key={i}>
                Chỗ trống {i + 1}
                <input
                  required
                  placeholder="Nhập từ hoặc cụm từ…"
                  maxLength={4000}
                  value={answers[i] ?? ''}
                  onChange={e => {
                    const next = [...answers];
                    next[i] = e.target.value;
                    change({ answers: next });
                  }}
                />
              </label>
            ))}
          {activity.type === 'typing' && (
            <label>
              Câu trả lời
              <textarea
                required
                placeholder="Viết câu theo yêu cầu…"
                maxLength={4000}
                value={text}
                onChange={e => change({ text: e.target.value })}
              />
            </label>
          )}
        </fieldset>
      )}
      {!quizFinished && (
        <button disabled={pending || locked || !valid || !onSubmit}>
          {pending
            ? 'Đang chấm…'
            : activity.type === 'quiz'
              ? 'Nộp bài'
              : 'Kiểm tra đáp án'}
        </button>
      )}
      {error && <p role="alert">{error}</p>}
      {displayed && (
        <div role="status">
          <strong>
            {displayed.correct === null
              ? 'Đã ghi nhận câu trả lời'
              : activity.type === 'quiz'
                ? `${displayed.earnedPoints}/${displayed.maxPoints} câu đúng · ${displayed.earnedPoints}/${displayed.maxPoints} điểm (${Math.round((100 * (displayed.earnedPoints ?? 0)) / displayed.maxPoints)}%)`
                : `${scoreCapped ? 0 : displayed.earnedPoints}/${displayed.maxPoints} điểm · ${displayed.correct ? 'Chính xác' : 'Chưa chính xác'}`}
          </strong>
          {displayed.feedback && (
            <p className="breakable">{displayed.feedback}</p>
          )}
          {displayed.quizReview && (
            <QuizReviewList review={displayed.quizReview} />
          )}
        </div>
      )}
      {quizFinished && (
        <button
          type="button"
          disabled={pending || locked || !onSubmit}
          onClick={() => change({ quizSelection: {} })}
        >
          Làm lại trắc nghiệm
        </button>
      )}
    </form>
  );
}
